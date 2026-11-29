using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SemiTest.Application.Abstractions;
using SemiTest.Application.TestRuns.ExecuteTestRun;
using SemiTest.Domain.Devices;
using SemiTest.Domain.Execution;
using SemiTest.Domain.Measurements;
using SemiTest.Domain.Safety;
using SemiTest.Domain.Specifications;
using SemiTest.Domain.Traceability;
using SemiTest.Infrastructure.Instruments.Simulation;
using SemiTest.Infrastructure.Persistence;
using SemiTest.Infrastructure.Safety;
using SemiTest.Infrastructure.Specifications;
using Xunit;

namespace SemiTest.Application.Tests;

public class TestExecutionCoordinatorTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly SemiTestDbContext _context;
    private readonly EfDeviceRepository _deviceRepo;
    private readonly EfSpecificationRepository _specRepo;
    private readonly EfTestRunRepository _testRunRepo;
    private readonly EfExecutionEventStore _eventStore;
    private readonly JsonSchemaSpecificationValidator _validator;
    private readonly SafetyChecker _safetyChecker;

    public TestExecutionCoordinatorTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<SemiTestDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new SemiTestDbContext(options);
        _context.Database.EnsureCreated();

        _deviceRepo = new EfDeviceRepository(_context);
        _specRepo = new EfSpecificationRepository(_context);
        _testRunRepo = new EfTestRunRepository(_context);
        _eventStore = new EfExecutionEventStore(_context);
        _validator = new JsonSchemaSpecificationValidator();
        _safetyChecker = new SafetyChecker(_deviceRepo);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task ExecuteAsync_WhenConditionsAreSafe_ExecutesStepsAndPasses()
    {
        // Arrange
        var safetyProfile = new DeviceSafetyProfile("MOSFET-Safe", "DEMO-MOSFET", 5.0m, 1.0m, 5.0m);
        await _deviceRepo.AddSafetyProfileAsync(safetyProfile);

        var device = new Device("SN-001", "DEMO-MOSFET", safetyProfile.Id);
        await _deviceRepo.AddAsync(device);

        var step = new TestStep("LEAK-001", "leakage_current", "uA", 0.0m, 10.0m, 1, new StimulusCondition(4.0m, "V"));
        var spec = new TestSpecification("MOSFET-SPEC", 1, "DEMO-MOSFET", new[] { step });
        await _specRepo.AddAsync(spec);

        var instrument = new SimulatedTestInstrument(new SimulatedInstrumentConfig { ArtificialDelayMs = 0 });
        var coordinator = new TestExecutionCoordinator(
            instrument,
            _validator,
            _safetyChecker,
            _testRunRepo,
            _deviceRepo,
            _specRepo,
            _eventStore);

        // Act
        var report = await coordinator.ExecuteAsync(new ExecuteTestRunRequest(device.Id, spec.Id));

        // Assert
        Assert.Equal("Completed", report.Status);
        Assert.Equal("Passed", report.OverallResult);
        Assert.Single(report.StepResults);
        Assert.Equal("Passed", report.StepResults[0].Status);

        var events = await _eventStore.GetEventsForRunAsync(report.TestRunId);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.TestRunCreated);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.SpecificationValidated);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.SafetyCheckPassed);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.TestRunStarted);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.MeasurementReceived);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.TestStepPassed);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.TestRunCompleted);
    }

    [Fact]
    public async Task ExecuteAsync_WhenSafetyViolationOccurs_RejectsRunAndNeverCallsInstrument()
    {
        // Arrange: Max 5V safety profile
        var safetyProfile = new DeviceSafetyProfile("MOSFET-Safe", "DEMO-MOSFET", 5.0m, 1.0m, 5.0m);
        await _deviceRepo.AddSafetyProfileAsync(safetyProfile);

        var device = new Device("SN-002", "DEMO-MOSFET", safetyProfile.Id);
        await _deviceRepo.AddAsync(device);

        // Step requests 8.0 V, exceeding 5.0 V limit!
        var unsafeStep = new TestStep("DANGEROUS-001", "leakage_current", "uA", 0.0m, 10.0m, 1, new StimulusCondition(8.0m, "V"));
        var spec = new TestSpecification("UNSAFE-SPEC", 1, "DEMO-MOSFET", new[] { unsafeStep });
        await _specRepo.AddAsync(spec);

        var countingInstrument = new CallCountingInstrument();
        var coordinator = new TestExecutionCoordinator(
            countingInstrument,
            _validator,
            _safetyChecker,
            _testRunRepo,
            _deviceRepo,
            _specRepo,
            _eventStore);

        // Act
        var report = await coordinator.ExecuteAsync(new ExecuteTestRunRequest(device.Id, spec.Id));

        // Assert
        Assert.Equal("Rejected", report.Status);
        Assert.Equal("Faulted", report.OverallResult);
        Assert.Empty(report.StepResults);

        // CRITICAL SAFETY REQUIREMENT: Instrument must never have been called!
        Assert.Equal(0, countingInstrument.CallCount);

        var events = await _eventStore.GetEventsForRunAsync(report.TestRunId);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.SafetyCheckRejected);
        Assert.DoesNotContain(events, e => e.EventType == ExecutionEventType.TestRunStarted);
    }

    [Fact]
    public async Task ExecuteAsync_WhenMeasurementOutOfSpec_RecordsFailedNotFaulted()
    {
        // Arrange
        var safetyProfile = new DeviceSafetyProfile("MOSFET-Safe", "DEMO-MOSFET", 5.0m, 1.0m, 5.0m);
        await _deviceRepo.AddSafetyProfileAsync(safetyProfile);

        var device = new Device("SN-003", "DEMO-MOSFET", safetyProfile.Id);
        await _deviceRepo.AddAsync(device);

        var step = new TestStep("LEAK-001", "leakage_current", "uA", 0.0m, 5.0m, 1, new StimulusCondition(4.0m, "V"));
        var spec = new TestSpecification("MOSFET-SPEC", 1, "DEMO-MOSFET", new[] { step });
        await _specRepo.AddAsync(spec);

        // Simulator configured to produce out-of-spec readings
        var instrument = new SimulatedTestInstrument(new SimulatedInstrumentConfig
        {
            SimulateOutOfSpec = true,
            ArtificialDelayMs = 0
        });

        var coordinator = new TestExecutionCoordinator(
            instrument,
            _validator,
            _safetyChecker,
            _testRunRepo,
            _deviceRepo,
            _specRepo,
            _eventStore);

        // Act
        var report = await coordinator.ExecuteAsync(new ExecuteTestRunRequest(device.Id, spec.Id));

        // Assert: Device failed measurement, but test run itself COMPLETED cleanly (not faulted)
        Assert.Equal("Completed", report.Status);
        Assert.Equal("Failed", report.OverallResult);
        Assert.Equal("Failed", report.StepResults[0].Status);

        var events = await _eventStore.GetEventsForRunAsync(report.TestRunId);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.TestStepFailed);
        Assert.Contains(events, e => e.EventType == ExecutionEventType.TestRunCompleted);
    }

    private class CallCountingInstrument : ITestInstrument
    {
        public string InstrumentId => "COUNTING-SMU";
        public int CallCount { get; private set; }

        public Task<Measurement> MeasureAsync(MeasurementRequest request, CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(new Measurement(request.Parameter, 1.0m, "uA", InstrumentId));
        }

        public Task ResetAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Configure(bool simulateOutOfSpec = false, bool simulateDisconnection = false, bool simulateTimeout = false, bool simulateDegradedQuality = false) { }
    }
}
