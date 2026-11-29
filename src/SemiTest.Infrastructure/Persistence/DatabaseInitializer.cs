using Microsoft.EntityFrameworkCore;
using SemiTest.Domain.Devices;
using SemiTest.Domain.Safety;
using SemiTest.Domain.Specifications;

namespace SemiTest.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task SeedAsync(SemiTestDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        // 1. MOSFET Safety Profile
        var mosfetSafety = await context.SafetyProfiles.FirstOrDefaultAsync(p => p.DeviceModel == "DEMO-MOSFET");
        if (mosfetSafety is null)
        {
            mosfetSafety = new DeviceSafetyProfile(
                name: "MOSFET-Standard-Limits",
                deviceModel: "DEMO-MOSFET",
                maxVoltageVolts: 5.0m,
                maxCurrentAmperes: 1.0m,
                maxPowerWatts: 5.0m);

            context.SafetyProfiles.Add(mosfetSafety);
            await context.SaveChangesAsync();
        }

        // 2. MOSFET Device
        var mosfetDevice = await context.Devices.FirstOrDefaultAsync(d => d.SerialNumber == "SN-MOSFET-2026-001");
        if (mosfetDevice is null)
        {
            mosfetDevice = new Device(
                serialNumber: "SN-MOSFET-2026-001",
                model: "DEMO-MOSFET",
                safetyProfileId: mosfetSafety.Id);

            context.Devices.Add(mosfetDevice);
            await context.SaveChangesAsync();
        }

        // 3. MOSFET Specification
        var mosfetSpec = await context.TestSpecifications.FirstOrDefaultAsync(s => s.SpecificationCode == "MOSFET-TEST-001" && s.Version == 1);
        if (mosfetSpec is null)
        {
            var step1 = new TestStep(
                stepCode: "LEAK-001",
                parameter: "leakage_current",
                unit: "uA",
                minimum: 0.0m,
                maximum: 10.0m,
                sequenceNumber: 1,
                stimulus: new StimulusCondition(4.0m, "V"));

            var step2 = new TestStep(
                stepCode: "RDSON-001",
                parameter: "on_resistance",
                unit: "mOhm",
                minimum: 10.0m,
                maximum: 35.0m,
                sequenceNumber: 2,
                stimulus: new StimulusCondition(4.5m, "V", 0.5m, "A"));

            mosfetSpec = new TestSpecification(
                specificationCode: "MOSFET-TEST-001",
                version: 1,
                deviceModel: "DEMO-MOSFET",
                steps: new[] { step1, step2 });

            context.TestSpecifications.Add(mosfetSpec);
            await context.SaveChangesAsync();
        }

        // 4. Power Diode Safety Profile
        var diodeSafety = await context.SafetyProfiles.FirstOrDefaultAsync(p => p.DeviceModel == "DEMO-DIODE");
        if (diodeSafety is null)
        {
            diodeSafety = new DeviceSafetyProfile(
                name: "DIODE-HighVoltage-Limits",
                deviceModel: "DEMO-DIODE",
                maxVoltageVolts: 100.0m,
                maxCurrentAmperes: 10.0m,
                maxPowerWatts: 50.0m);

            context.SafetyProfiles.Add(diodeSafety);
            await context.SaveChangesAsync();
        }

        // 5. Power Diode Device
        var diodeDevice = await context.Devices.FirstOrDefaultAsync(d => d.SerialNumber == "SN-DIODE-2026-002");
        if (diodeDevice is null)
        {
            diodeDevice = new Device(
                serialNumber: "SN-DIODE-2026-002",
                model: "DEMO-DIODE",
                safetyProfileId: diodeSafety.Id);

            context.Devices.Add(diodeDevice);
            await context.SaveChangesAsync();
        }

        // 6. Power Diode Specification
        var diodeSpec = await context.TestSpecifications.FirstOrDefaultAsync(s => s.SpecificationCode == "DIODE-TEST-001" && s.Version == 1);
        if (diodeSpec is null)
        {
            var dStep1 = new TestStep(
                stepCode: "VF-001",
                parameter: "forward_voltage",
                unit: "V",
                minimum: 0.60m,
                maximum: 0.85m,
                sequenceNumber: 1,
                stimulus: new StimulusCondition(1.0m, "V", 1.0m, "A"));

            var dStep2 = new TestStep(
                stepCode: "VBR-001",
                parameter: "breakdown_voltage",
                unit: "V",
                minimum: 60.0m,
                maximum: 80.0m,
                sequenceNumber: 2,
                stimulus: new StimulusCondition(70.0m, "V"));

            diodeSpec = new TestSpecification(
                specificationCode: "DIODE-TEST-001",
                version: 1,
                deviceModel: "DEMO-DIODE",
                steps: new[] { dStep1, dStep2 });

            context.TestSpecifications.Add(diodeSpec);
            await context.SaveChangesAsync();
        }
    }
}
