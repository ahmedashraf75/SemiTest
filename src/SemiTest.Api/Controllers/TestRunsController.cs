using Microsoft.AspNetCore.Mvc;
using SemiTest.Application.Abstractions;
using SemiTest.Application.TestRuns.ExecuteTestRun;
using SemiTest.Application.TestRuns.GetTestRun;
using SemiTest.Domain.Common;

namespace SemiTest.Api.Controllers;

[ApiController]
[Route("api/test-runs")]
public class TestRunsController : ControllerBase
{
    private readonly TestExecutionCoordinator _coordinator;
    private readonly ITestRunRepository _repository;
    private readonly IExecutionEventStore _eventStore;

    public TestRunsController(
        TestExecutionCoordinator coordinator,
        ITestRunRepository repository,
        IExecutionEventStore eventStore)
    {
        _coordinator = coordinator;
        _repository = repository;
        _eventStore = eventStore;
    }

    [HttpPost]
    public async Task<IActionResult> ExecuteTestRun([FromBody] ExecuteTestRunRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var report = await _coordinator.ExecuteAsync(request, cancellationToken);
            return Ok(report);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var run = await _repository.GetByIdAsync(id, cancellationToken);
        if (run is null)
            return NotFound(new { Message = $"Test run {id} was not found." });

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

        var report = new TestRunReportDto(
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

        return Ok(report);
    }

    [HttpGet("{id:int}/events")]
    public async Task<IActionResult> GetEvents(int id, CancellationToken cancellationToken)
    {
        var run = await _repository.GetByIdAsync(id, cancellationToken);
        if (run is null)
            return NotFound(new { Message = $"Test run {id} was not found." });

        var events = await _eventStore.GetEventsForRunAsync(id, cancellationToken);

        var eventDtos = events.Select(e => new ExecutionEventDto(
            e.Id,
            e.TestRunId,
            e.SequenceNumber,
            e.EventType.ToString(),
            e.Details,
            e.OccurredAt));

        return Ok(eventDtos);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var runs = await _repository.GetAllAsync(cancellationToken);

        var summaries = runs.Select(r => new TestRunSummaryDto(
            r.Id,
            r.DeviceId,
            r.SpecificationCode,
            r.SpecificationVersion,
            r.Status.ToString(),
            r.OverallResult.ToString(),
            r.StatusReason,
            r.CreatedAt,
            r.StartedAt,
            r.CompletedAt,
            r.StepResults.Count,
            r.StepResults.Count(s => s.Status == Domain.Execution.TestStepStatus.Passed),
            r.StepResults.Count(s => s.Status == Domain.Execution.TestStepStatus.Failed)));

        return Ok(summaries);
    }
}
