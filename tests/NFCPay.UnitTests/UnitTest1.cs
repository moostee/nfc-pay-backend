using Microsoft.Extensions.DependencyInjection;
using NFCPay.Application.Abstractions;
using NFCPay.Application.Models;
using NFCPay.Application.Services;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;
using NFCPay.Domain.ValueObjects;
using NFCPay.Infrastructure.InMemory;
using NFCPay.Infrastructure.Stores;

namespace NFCPay.UnitTests;

public sealed class UnitTest1
{
    [Fact]
    public void HmacSigner_roundtrips()
    {
        var keyId = "k1";
        var key = System.Text.Encoding.UTF8.GetBytes("unit-test-key");
        var signer = new HmacPaymentIntentSigner(new Dictionary<string, byte[]>
        {
            [keyId] = key
        });

        var payload = IntentTokenCodec.EncodePayload(new IntentTokenPayload(
            KeyId: keyId,
            Nonce: "n1",
            ExpiresAtUnixSeconds: DateTimeOffset.UtcNow.AddMinutes(1).ToUnixTimeSeconds(),
            MerchantId: Guid.NewGuid(),
            Amount: 12.34m,
            Currency: "USD"));

        var sig = signer.Sign(payload, keyId);
        Assert.True(signer.Verify(payload, sig, keyId));
        Assert.False(signer.Verify(payload, sig, "wrong"));
    }

    [Fact]
    public async Task ReplayProtector_is_single_use()
    {
        var replay = new InMemoryReplayProtector();
        var ok1 = await replay.TryMarkUsedAsync("nonce", TimeSpan.FromMinutes(1), CancellationToken.None);
        var ok2 = await replay.TryMarkUsedAsync("nonce", TimeSpan.FromMinutes(1), CancellationToken.None);
        Assert.True(ok1);
        Assert.False(ok2);
    }

    [Fact]
    public void LedgerEntry_requires_positive_amount()
    {
        var ex = Assert.Throws<DomainException>(() =>
            new LedgerEntry(
                LedgerEntryId.New(),
                WalletId.New(),
                LedgerEntryType.Credit,
                Money.Of(0m, Currency.From("USD")),
                "x",
                Guid.NewGuid(),
                DateTimeOffset.UtcNow));

        Assert.Contains("positive", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PaymentService_is_idempotent_by_passenger_and_key()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IPaymentIntentRepository, InMemoryPaymentIntentRepository>();
        services.AddSingleton<IPaymentAttemptRepository, InMemoryPaymentAttemptRepository>();
        services.AddSingleton<IWalletRepository, InMemoryWalletRepository>();
        services.AddSingleton<InMemoryLedgerRepository>();
        services.AddSingleton<ILedgerRepository>(sp => sp.GetRequiredService<InMemoryLedgerRepository>());
        services.AddSingleton<IDeviceRepository, InMemoryDeviceRepository>();

        services.AddSingleton<IReplayProtector, InMemoryReplayProtector>();
        services.AddSingleton<IClock>(new FixedClock(DateTimeOffset.UtcNow));

        var keyId = "k1";
        services.AddSingleton<IPaymentIntentSigner>(new HmacPaymentIntentSigner(new Dictionary<string, byte[]>
        {
            [keyId] = System.Text.Encoding.UTF8.GetBytes("unit-test-key")
        }));

        services.AddScoped(sp => new PaymentService(
            sp.GetRequiredService<IPaymentIntentRepository>(),
            sp.GetRequiredService<IPaymentAttemptRepository>(),
            sp.GetRequiredService<IWalletRepository>(),
            sp.GetRequiredService<ILedgerRepository>(),
            sp.GetRequiredService<IReplayProtector>(),
            sp.GetRequiredService<IDeviceRepository>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<IPaymentIntentSigner>(),
            signingKeyId: keyId));

        await using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();

        var svc = scope.ServiceProvider.GetRequiredService<PaymentService>();
        var wallets = scope.ServiceProvider.GetRequiredService<IWalletRepository>();
        var ledger = scope.ServiceProvider.GetRequiredService<ILedgerRepository>();
        var ledgerInMemory = scope.ServiceProvider.GetRequiredService<InMemoryLedgerRepository>();

        var merchantId = MerchantId.New();
        var passengerUserId = UserId.New();
        var passengerDeviceId = DeviceId.New();

        var amount = Money.Of(5m, Currency.From("USD"));
        var (intent, token) = await svc.CreateIntentAsync(merchantId, amount, TimeSpan.FromMinutes(3), CancellationToken.None);

        // preload passenger funds
        var passengerWallet = await wallets.GetOrCreateUserWalletAsync(passengerUserId, amount.Currency, CancellationToken.None);
        await ledger.AddAsync(new LedgerEntry(
            LedgerEntryId.New(),
            passengerWallet.Id,
            LedgerEntryType.Credit,
            Money.Of(50m, amount.Currency),
            "topup",
            Guid.NewGuid(),
            DateTimeOffset.UtcNow), CancellationToken.None);

        var idemKey = "idem-1";
        var a1 = await svc.ExecutePaymentAsync(token, passengerUserId, passengerDeviceId, idemKey, "ios", "1.0.0", CancellationToken.None);
        var a2 = await svc.ExecutePaymentAsync(token, passengerUserId, passengerDeviceId, idemKey, "ios", "1.0.0", CancellationToken.None);

        Assert.Equal(a1.Id, a2.Id);

        Assert.Equal(3, ledgerInMemory.CountEntries()); // 1 topup + 2 payment entries
        Assert.Equal(PaymentAttemptStatus.Succeeded, a1.Status);
        Assert.Equal(intent.Id, a1.IntentId);
    }

    private sealed class FixedClock : IClock
    {
        public FixedClock(DateTimeOffset now) => UtcNow = now;
        public DateTimeOffset UtcNow { get; }
    }
}
