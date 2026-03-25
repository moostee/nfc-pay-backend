using Microsoft.EntityFrameworkCore;
using NFCPay.Application.Abstractions;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Infrastructure.Persistence;

namespace NFCPay.Infrastructure.Repositories;

public sealed class EfLedgerRepository : ILedgerRepository
{
    private readonly NFCPayDbContext _db;

    public EfLedgerRepository(NFCPayDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(LedgerEntry entry, CancellationToken ct)
        => await _db.LedgerEntries.AddAsync(entry, ct);

    public async Task<decimal> GetWalletBalanceAsync(WalletId walletId, CancellationToken ct)
    {
        var credits = await _db.LedgerEntries
            .Where(x => x.WalletId == walletId && x.EntryType == LedgerEntryType.Credit)
            .SumAsync(x => x.Money.Amount, ct);

        var debits = await _db.LedgerEntries
            .Where(x => x.WalletId == walletId && x.EntryType == LedgerEntryType.Debit)
            .SumAsync(x => x.Money.Amount, ct);

        return credits - debits;
    }
}

