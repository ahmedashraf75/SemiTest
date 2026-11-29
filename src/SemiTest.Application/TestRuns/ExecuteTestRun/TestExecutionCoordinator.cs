using SemiTest.Application.Abstractions;
using SemiTest.Domain.Common;
using SemiTest.Domain.Execution;
using SemiTest.Domain.Measurements;
using SemiTest.Domain.Specifications;
using SemiTest.Domain.Traceability;

namespace SemiTest.Application.TestRuns.ExecuteTestRun;

public class TestExecutionCoordinator
{
    private readonly ITestInstrument _instrument;
    private readonly ISpecificationValidator _specificationValidator;
    private readonly ISafetyChecker _safetyChecker;
    private readonly ITestRunRepository _testRunRepository;
    private readonly IDeviceRepository _deviceRepository;
    private readonly ISpecificationRepository _specificationRepository;
    private readonly IExecutionEventStore _eventStore;
    private readonly MeasurementEvaluator _evaluator = new();

    public TestExecutionCoordinator(
        ITestInstrument instrument,
        ISpecificationValidator specificationValidator,
        ISafetyChecker safetyChecker,
        ITestRunRepository testRunRepository,
        IDeviceRepository deviceRepository,
        ISpecificationRepository specificationRepository,
        IExecutionEventStore eventStore)
    {
        _instrument = instrument;
        _specificationValidator = specificationValidator;
        _safetyChecker = safetyChecker;
        _testRunRepository = testRunRepository;
        _deviceRepository = deviceRepository;
        _specificationRepository = specificationRepository;
        _eventStore = eventStore;
    }

    public async Task<TestRunReportDto> ExecuteAsync(ExecuteTestRunRequest request, CancellationToken cancellationToken = default)
    {
        var device = await _deviceRepository.GetByIdAsync(request.DeviceId, cancellationToken)
            ?? throw new DomainException($"Device with ID {request.DeviceId} was not found.");

        TestSpecification? specification = null;
        if (request.SpecificationId.HasValue)
        {
            specification = await _specificationRepository.GetByIdAsync(request.SpecificationId.Value, cancellationToken);
        }

        if (specification is null && !string.IsNullOrWhiteSpace(request.RawSpecificationJson))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(request.RawSpecificationJson);
                var root = doc.RootElement;
                var code = root.TryGetProperty("specificationCode", out var cProp) ? cProp.GetString() ?? "CUSTOM-SPEC" : "CUSTOM-SPEC";
                var ver = root.TryGetProperty("version", out var vProp) ? vProp.GetInt32() : 1;
                var model = root.TryGetProperty("deviceModel", out var mProp) ? mProp.GetString() ?? device.Model : device.Model;

                var existing = await _specificationRepository.GetByCodeAndVersionAsync(code, ver, cancellationToken);
                if (existing != null)
                {
                    specification = existing;
                }
                else
                {
                    var maxVer = await _specificationRepository.GetMaxVersionAsync(code, cancellationToken);
                    if (maxVer >= ver)
                    {
                        ver = maxVer + 1;
                    }

                    var steps = new List<TestStep>();
                    if (root.TryGetProperty("steps", out var stepsProp) && stepsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        int idx = 1;
                        foreach (var s in stepsProp.EnumerateArray())
                        {
                            var sCode = s.GetProperty("stepCode").GetString() ?? $"STEP-{idx}";
                            var param = s.GetProperty("parameter").GetString() ?? "generic";
                            var unit = s.GetProperty("unit").GetString() ?? "V";
                            var min = s.GetProperty("minimum").GetDecimal();
                            var max = s.GetProperty("maximum").GetDecimal();
                            StimulusCondition? stim = null;
                            if (s.TryGetProperty("stimulus", out var stimProp))
                            {
                                var sV = stimProp.GetProperty("voltage").GetDecimal();
                                var sVU = stimProp.GetProperty("unit").GetString() ?? "V";
                                decimal? sI = stimProp.TryGetProperty("current", out var iProp) ? iProp.GetDecimal() : null;
                                string? sIU = stimProp.TryGetProperty("currentUnit", out var iuProp) ? iuProp.GetString() : null;
                                stim = new StimulusCondition(sV, sVU, sI, sIU);
                            }
                            steps.Add(new TestStep(sCode, param, unit, min, max, idx++, stim));
                        }
                    }
                    var parsedSpec = new TestSpecification(code, ver, model, steps);
                    specification = await _specificationRepository.AddAsync(parsedSpec, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                throw new DomainException($"Failed to parse specification JSON: {ex.Message}");
            }
        }

        if (specification is null)
        {
            throw new DomainException("Specification could not be located. Provide a valid SpecificationId or valid JSON payload.");
        }

        if (request.Simulation != null)
        {
            _instrument.Configure(
                request.Simulation.SimulateOutOfSpec,
                request.Simulation.SimulateDisconnection,
                request.Simulation.SimulateTimeout,
                request.Simulation.SimulateDegradedQuality);
        }

        var run = new TestRun(
            device.Id,
            specification.Id,
            specification.SpecificationCode,
            specification.Version);

        run = await _testRunRepository.AddAsync(run, cancellationToken);

        var seq = 1;
        await AppendEventAsync(run.Id, seq++, ExecutionEventType.TestRunCreated,
            $"Test run created for device '{device.SerialNumber}' ({device.Model}) against spec '{specification.SpecificationCode}' v{specification.Version}.", cancellationToken);

        // 1. Structural & Semantic Validation
        run.MarkValidating();
        await _testRunRepository.UpdateAsync(run, cancellationToken);

        var specValidation = await _specificationValidator.ValidateAsync(specification, request.RawSpecificationJson, cancellationToken);
        if (!specValidation.IsValid)
        {
            var reason = string.Join("; ", specValidation.Errors);
            run.RejectSpecification(reason);
            await _testRunRepository.UpdateAsync(run, cancellationToken);
            await AppendEventAsync(run.Id, seq++, ExecutionEventType.SpecificationRejected, reason, cancellationToken);
            return MapToReport(run);
        }

        await AppendEventAsync(run.Id, seq++, ExecutionEventType.SpecificationValidated, "Specification passed all structural and domain rules.", cancellationToken);

        // 2. Preflight Safety Check
        run.MarkSafetyChecking();
        await _testRunRepository.UpdateAsync(run, cancellationToken);

        var safetyCheck = await _safetyChecker.CheckSpecificationAsync(specification, device.Id, cancellationToken);
        if (!safetyCheck.IsSafe)
        {
            var reason = safetyCheck.RejectionReason ?? "Safety limits violated.";
            if (safetyCheck.Violations.Count > 0)
            {
                reason += " Details: " + string.Join("; ", safetyCheck.Violations);
            }

            run.RejectSafety(reason);
            await _testRunRepository.UpdateAsync(run, cancellationToken);
            await AppendEventAsync(run.Id, seq++, ExecutionEventType.SafetyCheckRejected, reason, cancellationToken);
            return MapToReport(run);
        }

        await AppendEventAsync(run.Id, seq++, ExecutionEventType.SafetyCheckPassed, "Preflight safety checks verified against device safety profile.", cancellationToken);

        // 3. Ready & Start Execution
        run.MarkReady();
        run.StartExecution();
        await _testRunRepository.UpdateAsync(run, cancellationToken);
        await AppendEventAsync(run.Id, seq++, ExecutionEventType.TestRunStarted, "Test execution commenced on simulated bench.", cancellationToken);

        var options = request.Options ?? new ExecutionOptions();

        // 4. Step Loop
        foreach (var step in specification.Steps.OrderBy(s => s.SequenceNumber))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                run.Abort("Execution aborted by operator cancellation request.");
                await AppendEventAsync(run.Id, seq++, ExecutionEventType.TestRunAborted, "Run cancelled.", cancellationToken);
                break;
            }

            await AppendEventAsync(run.Id, seq++, ExecutionEventType.TestStepStarted, $"Starting step {step.StepCode} ({step.Parameter}).", cancellationToken);

            // Per-command safety check
            var stepSafety = await _safetyChecker.CheckStepAsync(step, device.Id, cancellationToken);
            if (!stepSafety.IsSafe)
            {
                var faultReason = $"Step safety violation: {string.Join("; ", stepSafety.Violations)}";
                var faultResult = new StepResult(
                    step.Id,
                    step.StepCode,
                    step.Parameter,
                    null,
                    step.Unit,
                    step.Minimum,
                    step.Maximum,
                    TestStepStatus.Faulted,
                    faultReason,
                    _instrument.InstrumentId);

                run.RecordStepResult(faultResult);
                await AppendEventAsync(run.Id, seq++, ExecutionEventType.TestStepFaulted, faultReason, cancellationToken);

                if (options.StopOnFirstFailure)
                    break;

                continue;
            }

            // Command execution to instrument
            try
            {
                var stimulusVoltage = step.Stimulus?.Voltage ?? 0m;
                var stimulusVoltageUnit = step.Stimulus?.Unit ?? "V";

                var measurement = await _instrument.MeasureAsync(new MeasurementRequest(
                    step.StepCode,
                    step.Parameter,
                    stimulusVoltage,
                    stimulusVoltageUnit,
                    step.Stimulus?.Current,
                    step.Stimulus?.CurrentUnit), cancellationToken);

                await AppendEventAsync(run.Id, seq++, ExecutionEventType.MeasurementReceived,
                    $"Observed {measurement.Value} {measurement.Unit} from {measurement.InstrumentId} (Quality: {measurement.Quality}).", cancellationToken);

                var eval = _evaluator.Evaluate(step, measurement);
                var stepStatus = eval.Status switch
                {
                    EvaluationStatus.Passed => TestStepStatus.Passed,
                    EvaluationStatus.Failed => TestStepStatus.Failed,
                    _ => TestStepStatus.Faulted
                };

                var stepResult = new StepResult(
                    step.Id,
                    step.StepCode,
                    step.Parameter,
                    measurement.Value,
                    measurement.Unit,
                    step.Minimum,
                    step.Maximum,
                    stepStatus,
                    eval.Message,
                    measurement.InstrumentId);

                run.RecordStepResult(stepResult);

                var eventType = stepStatus switch
                {
                    TestStepStatus.Passed => ExecutionEventType.TestStepPassed,
                    TestStepStatus.Failed => ExecutionEventType.TestStepFailed,
                    _ => ExecutionEventType.TestStepFaulted
                };

                await AppendEventAsync(run.Id, seq++, eventType, eval.Message, cancellationToken);

                if (stepStatus == TestStepStatus.Failed && options.StopOnFirstFailure)
                {
                    break;
                }
            }
            catch (Exception ex)
            {
                var errorMsg = $"Instrument exception during step {step.StepCode}: {ex.Message}";
                var faultResult = new StepResult(
                    step.Id,
                    step.StepCode,
                    step.Parameter,
                    null,
                    step.Unit,
                    step.Minimum,
                    step.Maximum,
                    TestStepStatus.Faulted,
                    errorMsg,
                    _instrument.InstrumentId);

                run.RecordStepResult(faultResult);
                await AppendEventAsync(run.Id, seq++, ExecutionEventType.TestStepFaulted, errorMsg, cancellationToken);

                if (options.StopOnFirstFailure)
                    break;
            }

            if (options.StepDelayMs > 0)
            {
                await Task.Delay(options.StepDelayMs, cancellationToken);
            }
        }

        // 5. Completion
        if (run.Status == TestRunStatus.Running)
        {
            run.CompleteExecution();
            await AppendEventAsync(run.Id, seq++, ExecutionEventType.TestRunCompleted,
                $"Test run completed with overall result: {run.OverallResult}.", cancellationToken);
        }

        await _testRunRepository.UpdateAsync(run, cancellationToken);
        return MapToReport(run);
    }

    private async Task AppendEventAsync(int runId, int seq, ExecutionEventType type, string details, CancellationToken ct)
    {
        var evt = new ExecutionEvent(runId, seq, type, details);
        await _eventStore.AppendEventAsync(evt, ct);
    }

    private static TestRunReportDto MapToReport(TestRun run)
    {
        var stepDtos = run.StepResults.Select(s => new StepResultDto(
            s.StepCode,
            s.Parameter,
            s.MeasuredValue,
            s.Unit,
            s.Minimum,
            s.Maximum,
            s.Status.ToString(),
            s.EvaluationMessage,
            s.InstrumentId,
            s.MeasuredAt)).ToList();

        return new TestRunReportDto(
            run.Id,
            run.DeviceId,
            run.SpecificationCode,
            run.SpecificationVersion,
            run.Status.ToString(),
            run.OverallResult.ToString(),
            run.StatusReason,
            run.CreatedAt,
            run.StartedAt,
            run.CompletedAt,
            stepDtos);
    }
}
