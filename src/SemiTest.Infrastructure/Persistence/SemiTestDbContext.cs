using Microsoft.EntityFrameworkCore;
using SemiTest.Domain.Devices;
using SemiTest.Domain.Execution;
using SemiTest.Domain.Safety;
using SemiTest.Domain.Specifications;
using SemiTest.Domain.Traceability;

namespace SemiTest.Infrastructure.Persistence;

public class SemiTestDbContext : DbContext
{
    public SemiTestDbContext(DbContextOptions<SemiTestDbContext> options) : base(options)
    {
    }

    public DbSet<Device> Devices => Set<Device>();
    public DbSet<DeviceSafetyProfile> SafetyProfiles => Set<DeviceSafetyProfile>();
    public DbSet<TestSpecification> TestSpecifications => Set<TestSpecification>();
    public DbSet<TestStep> TestSteps => Set<TestStep>();
    public DbSet<TestRun> TestRuns => Set<TestRun>();
    public DbSet<StepResult> StepResults => Set<StepResult>();
    public DbSet<ExecutionEvent> ExecutionEvents => Set<ExecutionEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Device
        modelBuilder.Entity<Device>(b =>
        {
            b.HasKey(d => d.Id);
            b.Property(d => d.SerialNumber).IsRequired().HasMaxLength(100);
            b.HasIndex(d => d.SerialNumber).IsUnique();
            b.Property(d => d.Model).IsRequired().HasMaxLength(100);
            b.HasOne(d => d.SafetyProfile)
                .WithMany()
                .HasForeignKey(d => d.SafetyProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Safety Profile
        modelBuilder.Entity<DeviceSafetyProfile>(b =>
        {
            b.HasKey(p => p.Id);
            b.Property(p => p.Name).IsRequired().HasMaxLength(100);
            b.Property(p => p.DeviceModel).IsRequired().HasMaxLength(100);
            b.Property(p => p.MaxVoltageVolts).HasPrecision(18, 4);
            b.Property(p => p.MaxCurrentAmperes).HasPrecision(18, 6);
            b.Property(p => p.MaxPowerWatts).HasPrecision(18, 4);
        });

        // Test Specification
        modelBuilder.Entity<TestSpecification>(b =>
        {
            b.HasKey(s => s.Id);
            b.Property(s => s.SpecificationCode).IsRequired().HasMaxLength(100);
            b.Property(s => s.DeviceModel).IsRequired().HasMaxLength(100);
            b.HasIndex(s => new { s.SpecificationCode, s.Version }).IsUnique();
            b.HasMany(s => s.Steps)
                .WithOne()
                .HasForeignKey(st => st.SpecificationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Test Step
        modelBuilder.Entity<TestStep>(b =>
        {
            b.HasKey(st => st.Id);
            b.Property(st => st.StepCode).IsRequired().HasMaxLength(100);
            b.Property(st => st.Parameter).IsRequired().HasMaxLength(100);
            b.Property(st => st.Unit).IsRequired().HasMaxLength(20);
            b.Property(st => st.Minimum).HasPrecision(18, 6);
            b.Property(st => st.Maximum).HasPrecision(18, 6);
            b.OwnsOne(st => st.Stimulus, stim =>
            {
                stim.Property(s => s.Voltage).HasPrecision(18, 4);
                stim.Property(s => s.Unit).HasMaxLength(20);
                stim.Property(s => s.Current).HasPrecision(18, 6);
                stim.Property(s => s.CurrentUnit).HasMaxLength(20);
            });
        });

        // Test Run
        modelBuilder.Entity<TestRun>(b =>
        {
            b.HasKey(r => r.Id);
            b.Property(r => r.SpecificationCode).IsRequired().HasMaxLength(100);
            b.Property(r => r.Status).HasConversion<string>().HasMaxLength(50);
            b.Property(r => r.OverallResult).HasConversion<string>().HasMaxLength(50);
            b.HasMany(r => r.StepResults)
                .WithOne()
                .HasForeignKey(sr => sr.TestRunId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Step Result
        modelBuilder.Entity<StepResult>(b =>
        {
            b.HasKey(sr => sr.Id);
            b.Property(sr => sr.StepCode).IsRequired().HasMaxLength(100);
            b.Property(sr => sr.Parameter).IsRequired().HasMaxLength(100);
            b.Property(sr => sr.Unit).IsRequired().HasMaxLength(20);
            b.Property(sr => sr.MeasuredValue).HasPrecision(18, 6);
            b.Property(sr => sr.Minimum).HasPrecision(18, 6);
            b.Property(sr => sr.Maximum).HasPrecision(18, 6);
            b.Property(sr => sr.Status).HasConversion<string>().HasMaxLength(50);
            b.Property(sr => sr.InstrumentId).HasMaxLength(100);
        });

        // Execution Event (Append-only audit trail)
        modelBuilder.Entity<ExecutionEvent>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.EventType).HasConversion<string>().HasMaxLength(50);
            b.Property(e => e.Details).IsRequired();
            b.HasIndex(e => new { e.TestRunId, e.SequenceNumber });
        });
    }
}
