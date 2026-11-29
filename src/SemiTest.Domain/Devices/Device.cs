using SemiTest.Domain.Common;
using SemiTest.Domain.Safety;

namespace SemiTest.Domain.Devices;

public class Device : Entity
{
    public string SerialNumber { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public int SafetyProfileId { get; private set; }
    public DeviceSafetyProfile? SafetyProfile { get; private set; }

    private Device() { } // EF Core

    public Device(string serialNumber, string model, int safetyProfileId)
    {
        if (string.IsNullOrWhiteSpace(serialNumber))
            throw new DomainException("Device serial number cannot be empty.");

        if (string.IsNullOrWhiteSpace(model))
            throw new DomainException("Device model cannot be empty.");

        SerialNumber = serialNumber.Trim();
        Model = model.Trim();
        SafetyProfileId = safetyProfileId;
    }

    public void AttachSafetyProfile(DeviceSafetyProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        SafetyProfile = profile;
        SafetyProfileId = profile.Id;
    }
}
