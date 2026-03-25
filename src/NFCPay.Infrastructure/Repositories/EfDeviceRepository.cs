using Microsoft.EntityFrameworkCore;
using NFCPay.Application.Abstractions;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;
using NFCPay.Infrastructure.Persistence;

namespace NFCPay.Infrastructure.Repositories;

public sealed class EfDeviceRepository : IDeviceRepository
{
    private readonly NFCPayDbContext _db;

    public EfDeviceRepository(NFCPayDbContext db)
    {
        _db = db;
    }

    public Task<Device?> GetAsync(DeviceId id, CancellationToken ct)
        => _db.Devices.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<Device> BindIfMissingAsync(DeviceId deviceId, UserId userId, string platform, string appVersion, DateTimeOffset now, CancellationToken ct)
    {
        var existing = await GetAsync(deviceId, ct);
        if (existing is not null)
        {
            return existing;
        }

        var device = new Device(deviceId, userId, now, platform, appVersion);
        await _db.Devices.AddAsync(device, ct);
        await _db.SaveChangesAsync(ct);
        return device;
    }
}

