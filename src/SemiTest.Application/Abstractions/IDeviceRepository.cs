using SemiTest.Domain.Devices;
using SemiTest.Domain.Safety;

namespace SemiTest.Application.Abstractions;

public interface IDeviceRepository
{
    Task<Device?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Device?> GetBySerialNumberAsync(string serialNumber, CancellationToken cancellationToken = default);
    Task<DeviceSafetyProfile?> GetSafetyProfileForDeviceAsync(int deviceId, CancellationToken cancellationToken = default);
    Task<DeviceSafetyProfile?> GetSafetyProfileByIdAsync(int profileId, CancellationToken cancellationToken = default);
    Task<Device> AddAsync(Device device, CancellationToken cancellationToken = default);
    Task<DeviceSafetyProfile> AddSafetyProfileAsync(DeviceSafetyProfile profile, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Device>> GetAllAsync(CancellationToken cancellationToken = default);
}
