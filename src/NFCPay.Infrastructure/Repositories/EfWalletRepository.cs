using Microsoft.EntityFrameworkCore;
using NFCPay.Application.Abstractions;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;
using NFCPay.Domain.ValueObjects;
using NFCPay.Infrastructure.Persistence;

namespace NFCPay.Infrastructure.Repositories;

public sealed class EfWalletRepository : IWalletRepository
{
    private readonly NFCPayDbContext _db;

    public EfWalletRepository(NFCPayDbContext db)
    {
        _db = db;
    }

    public async Task<Wallet> GetOrCreateUserWalletAsync(UserId userId, Currency currency, CancellationToken ct)
        => await GetOrCreateAsync("user", userId.Value, currency, ct);

    public async Task<Wallet> GetOrCreateMerchantWalletAsync(MerchantId merchantId, Currency currency, CancellationToken ct)
        => await GetOrCreateAsync("merchant", merchantId.Value, currency, ct);

    private async Task<Wallet> GetOrCreateAsync(string ownerType, Guid ownerId, Currency currency, CancellationToken ct)
    {
        var existing = await _db.Wallets.FirstOrDefaultAsync(x => x.OwnerType == ownerType && x.OwnerId == ownerId && x.Currency == currency, ct);
        if (existing is not null)
        {
            return existing;
        }

        var wallet = new Wallet(WalletId.New(), ownerType, ownerId, currency, DateTimeOffset.UtcNow);
        await _db.Wallets.AddAsync(wallet, ct);
        await _db.SaveChangesAsync(ct);
        return wallet;
    }
}

