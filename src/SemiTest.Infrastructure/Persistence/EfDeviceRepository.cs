using Microsoft.EntityFrameworkCore;
using SemiTest.Application.Abstractions;
using SemiTest.Domain.Devices;
using SemiTest.Domain.Safety;

namespace SemiTest.Infrastructure.Persistence;

public class EfDeviceRepository : IDeviceRepository
{
    private readonly SemiTestDbContext _context;

    public EfDeviceRepository(SemiTestDbContext context)
    {
        _context = context;
    }

    public Task<Device?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Devices
            .Include(d => d.SafetyProfile)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public Task<Device?> GetBySerialNumberAsync(string serialNumber, CancellationToken cancellationToken = default)
    {
        return _context.Devices
            .Include(d => d.SafetyProfile)
            .FirstOrDefaultAsync(d => d.SerialNumber == serialNumber, cancellationToken);
    }

    public async Task<DeviceSafetyProfile?> GetSafetyProfileForDeviceAsync(int deviceId, CancellationToken cancellationToken = default)
    {
        var device = await _context.Devices
            .Include(d => d.SafetyProfile)
            .FirstOrDefaultAsync(d => d.Id == deviceId, cancellationToken);

        return device?.SafetyProfile;
    }

    public Task<DeviceSafetyProfile?> GetSafetyProfileByIdAsync(int profileId, CancellationToken cancellationToken = default)
    {
        return _context.SafetyProfiles.FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken);
    }

    public async Task<Device> AddAsync(Device device, CancellationToken cancellationToken = default)
    {
        _context.Devices.Add(device);
        await _context.SaveChangesAsync(cancellationToken);
        return device;
    }

    public async Task<DeviceSafetyProfile> AddSafetyProfileAsync(DeviceSafetyProfile profile, CancellationToken cancellationToken = default)
    {
        _context.SafetyProfiles.Add(profile);
        await _context.SaveChangesAsync(cancellationToken);
        return profile;
    }

    public async Task<IReadOnlyList<Device>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .Include(d => d.SafetyProfile)
            .OrderBy(d => d.Id)
            .ToListAsync(cancellationToken);
    }
}
