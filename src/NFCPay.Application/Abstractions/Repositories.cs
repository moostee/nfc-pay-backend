using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Application.Abstractions;

public interface IPaymentIntentRepository
{
    Task AddAsync(PaymentIntent intent, CancellationToken ct);
    Task<PaymentIntent?> GetByIdAsync(PaymentIntentId id, CancellationToken ct);
    Task<PaymentIntent?> GetByNonceAsync(string nonce, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface IPaymentAttemptRepository
{
    Task<PaymentAttempt?> GetByPassengerAndIdempotencyKeyAsync(UserId passengerUserId, string idempotencyKey, CancellationToken ct);
    Task AddAsync(PaymentAttempt attempt, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface IWalletRepository
{
    Task<Wallet> GetOrCreateUserWalletAsync(UserId userId, Currency currency, CancellationToken ct);
    Task<Wallet> GetOrCreateMerchantWalletAsync(MerchantId merchantId, Currency currency, CancellationToken ct);
}

public interface ILedgerRepository
{
    Task AddAsync(LedgerEntry entry, CancellationToken ct);
    Task<decimal> GetWalletBalanceAsync(WalletId walletId, CancellationToken ct);
}

public interface IDeviceRepository
{
    Task<Device?> GetAsync(DeviceId id, CancellationToken ct);
    Task<Device> BindIfMissingAsync(DeviceId deviceId, UserId userId, string platform, string appVersion, DateTimeOffset now, CancellationToken ct);
}

