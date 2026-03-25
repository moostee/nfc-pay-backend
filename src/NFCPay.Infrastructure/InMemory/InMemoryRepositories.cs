using System.Collections.Concurrent;
using NFCPay.Application.Abstractions;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Infrastructure.InMemory;

public sealed class InMemoryPaymentIntentRepository : IPaymentIntentRepository
{
    private readonly ConcurrentDictionary<Guid, PaymentIntent> _byId = new();
    private readonly ConcurrentDictionary<string, PaymentIntent> _byNonce = new(StringComparer.Ordinal);

    public Task AddAsync(PaymentIntent intent, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _byId[intent.Id.Value] = intent;
        _byNonce[intent.Nonce] = intent;
        return Task.CompletedTask;
    }

    public Task<PaymentIntent?> GetByIdAsync(PaymentIntentId id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_byId.TryGetValue(id.Value, out var v) ? v : null);
    }

    public Task<PaymentIntent?> GetByNonceAsync(string nonce, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_byNonce.TryGetValue(nonce, out var v) ? v : null);
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}

public sealed class InMemoryPaymentAttemptRepository : IPaymentAttemptRepository
{
    private readonly ConcurrentDictionary<Guid, PaymentAttempt> _byId = new();
    private readonly ConcurrentDictionary<string, PaymentAttempt> _byPassengerAndKey = new(StringComparer.Ordinal);

    public Task<PaymentAttempt?> GetByPassengerAndIdempotencyKeyAsync(UserId passengerUserId, string idempotencyKey, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var k = $"{passengerUserId.Value:N}::{idempotencyKey}";
        return Task.FromResult(_byPassengerAndKey.TryGetValue(k, out var v) ? v : null);
    }

    public Task AddAsync(PaymentAttempt attempt, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _byId[attempt.Id.Value] = attempt;
        _byPassengerAndKey[$"{attempt.PassengerUserId.Value:N}::{attempt.IdempotencyKey}"] = attempt;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}

public sealed class InMemoryWalletRepository : IWalletRepository
{
    private readonly ConcurrentDictionary<string, Wallet> _wallets = new(StringComparer.Ordinal);

    public Task<Wallet> GetOrCreateUserWalletAsync(UserId userId, Currency currency, CancellationToken ct)
        => GetOrCreateAsync("user", userId.Value, currency, ct);

    public Task<Wallet> GetOrCreateMerchantWalletAsync(MerchantId merchantId, Currency currency, CancellationToken ct)
        => GetOrCreateAsync("merchant", merchantId.Value, currency, ct);

    private Task<Wallet> GetOrCreateAsync(string ownerType, Guid ownerId, Currency currency, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var k = $"{ownerType}::{ownerId:N}::{currency.Code}";
        var wallet = _wallets.GetOrAdd(k, _ => new Wallet(WalletId.New(), ownerType, ownerId, currency, DateTimeOffset.UtcNow));
        return Task.FromResult(wallet);
    }
}

public sealed class InMemoryLedgerRepository : ILedgerRepository
{
    private readonly ConcurrentBag<LedgerEntry> _entries = new();

    public Task AddAsync(LedgerEntry entry, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _entries.Add(entry);
        return Task.CompletedTask;
    }

    public Task<decimal> GetWalletBalanceAsync(WalletId walletId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        decimal credits = 0, debits = 0;
        foreach (var e in _entries)
        {
            if (e.WalletId != walletId) continue;
            if (e.EntryType == LedgerEntryType.Credit) credits += e.Money.Amount;
            if (e.EntryType == LedgerEntryType.Debit) debits += e.Money.Amount;
        }

        return Task.FromResult(credits - debits);
    }

    public int CountEntries() => _entries.Count;
}

public sealed class InMemoryDeviceRepository : IDeviceRepository
{
    private readonly ConcurrentDictionary<Guid, Device> _devices = new();

    public Task<Device?> GetAsync(DeviceId id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_devices.TryGetValue(id.Value, out var v) ? v : null);
    }

    public Task<Device> BindIfMissingAsync(DeviceId deviceId, UserId userId, string platform, string appVersion, DateTimeOffset now, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var device = _devices.GetOrAdd(deviceId.Value, _ => new Device(deviceId, userId, now, platform, appVersion));
        return Task.FromResult(device);
    }
}

