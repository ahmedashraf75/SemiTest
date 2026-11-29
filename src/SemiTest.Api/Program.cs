using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using SemiTest.Application.Abstractions;
using SemiTest.Application.TestRuns.ExecuteTestRun;
using SemiTest.Infrastructure.Instruments.Simulation;
using SemiTest.Infrastructure.Persistence;
using SemiTest.Infrastructure.Safety;
using SemiTest.Infrastructure.Specifications;

var builder = WebApplication.CreateBuilder(args);

// Controllers & OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Persistence: SQLite
builder.Services.AddDbContext<SemiTestDbContext>(options =>
{
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") 
        ?? "Data Source=semitest.db");
});

// Repositories & Traceability
builder.Services.AddScoped<IDeviceRepository, EfDeviceRepository>();
builder.Services.AddScoped<ISpecificationRepository, EfSpecificationRepository>();
builder.Services.AddScoped<ITestRunRepository, EfTestRunRepository>();
builder.Services.AddScoped<IExecutionEventStore, EfExecutionEventStore>();
builder.Services.AddScoped<ReportQueries>();

// Domain & Hardware Abstractions
builder.Services.AddSingleton<ISpecificationValidator, JsonSchemaSpecificationValidator>();
builder.Services.AddScoped<ISafetyChecker, SafetyChecker>();
builder.Services.AddSingleton<ITestInstrument, SimulatedTestInstrument>();

// Application Orchestrator
builder.Services.AddScoped<TestExecutionCoordinator>();

var app = builder.Build();

// Automatically ensure SQLite schema and seed demo MOSFET device & spec
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SemiTestDbContext>();
    await DatabaseInitializer.SeedAsync(db);
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapOpenApi();
app.MapScalarApiReference(); // Interactive API console at /scalar/v1

app.MapControllers();

app.Run();
