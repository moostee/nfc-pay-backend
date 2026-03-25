using NFCPay.Application.Abstractions;
using NFCPay.Application.Models;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Application.Services;

public sealed class PaymentService
{
    private readonly IPaymentIntentRepository _intents;
    private readonly IPaymentAttemptRepository _attempts;
    private readonly IWalletRepository _wallets;
    private readonly ILedgerRepository _ledger;
    private readonly IReplayProtector _replay;
    private readonly IDeviceRepository _devices;
    private readonly IClock _clock;
    private readonly IPaymentIntentSigner _signer;
    private readonly string _signingKeyId;

    public PaymentService(
        IPaymentIntentRepository intents,
        IPaymentAttemptRepository attempts,
        IWalletRepository wallets,
        ILedgerRepository ledger,
        IReplayProtector replay,
        IDeviceRepository devices,
        IClock clock,
        IPaymentIntentSigner signer,
        string signingKeyId)
    {
        _intents = intents;
        _attempts = attempts;
        _wallets = wallets;
        _ledger = ledger;
        _replay = replay;
        _devices = devices;
        _clock = clock;
        _signer = signer;
        _signingKeyId = signingKeyId;
    }

    public async Task<(PaymentIntent Intent, string IntentToken)> CreateIntentAsync(
        MerchantId merchantId,
        Money amount,
        TimeSpan ttl,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var intent = new PaymentIntent(
            PaymentIntentId.New(),
            merchantId,
            amount,
            nonce: Guid.NewGuid().ToString("N"),
            expiresAt: now.Add(ttl),
            createdAt: now);

        await _intents.AddAsync(intent, ct);
        await _intents.SaveChangesAsync(ct);

        var payload = new IntentTokenPayload(
            KeyId: _signingKeyId,
            Nonce: intent.Nonce,
            ExpiresAtUnixSeconds: IntentTokenCodec.ToUnixSeconds(intent.ExpiresAt),
            MerchantId: intent.MerchantId.Value,
            Amount: intent.Amount.Amount,
            Currency: intent.Amount.Currency.Code);

        var payloadB64 = IntentTokenCodec.EncodePayload(payload);
        var sigB64 = _signer.Sign(payloadB64, _signingKeyId);
        var token = new SignedIntentToken(payloadB64, sigB64).ToString();
        return (intent, token);
    }

    public async Task<(PaymentIntent Intent, IntentTokenPayload Payload)> ResolveIntentAsync(string intentToken, DeviceId? passengerDeviceId, CancellationToken ct)
    {
        if (!SignedIntentToken.TryParse(intentToken, out var parsed) || parsed is null)
        {
            throw new DomainException("Invalid token format.");
        }

        var payload = IntentTokenCodec.DecodePayload(parsed.PayloadBase64Url);
        if (!_signer.Verify(parsed.PayloadBase64Url, parsed.SignatureBase64Url, payload.KeyId))
        {
            throw new DomainException("Invalid token signature.");
        }

        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(payload.ExpiresAtUnixSeconds);
        if (_clock.UtcNow >= expiresAt)
        {
            throw new DomainException("Token expired.");
        }

        var intent = await _intents.GetByNonceAsync(payload.Nonce, ct);
        if (intent is null)
        {
            throw new DomainException("PaymentIntent not found.");
        }

        // Optional: record session signals in Infrastructure by intercepting at API.
        _ = passengerDeviceId;

        return (intent, payload);
    }

    public async Task<PaymentAttempt> ExecutePaymentAsync(
        string intentToken,
        UserId passengerUserId,
        DeviceId deviceId,
        string idempotencyKey,
        string devicePlatform,
        string appVersion,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;

        // bind device (MVP)
        await _devices.BindIfMissingAsync(deviceId, passengerUserId, devicePlatform, appVersion, now, ct);

        // app-level idempotency (DB uniqueness should also exist in persistence)
        var prior = await _attempts.GetByPassengerAndIdempotencyKeyAsync(passengerUserId, idempotencyKey, ct);
        if (prior is not null)
        {
            return prior;
        }

        var (intent, payload) = await ResolveIntentAsync(intentToken, deviceId, ct);
        intent.EnsureNotExpired(now);
        if (intent.Status == PaymentIntentStatus.Paid)
        {
            throw new DomainException("PaymentIntent already paid.");
        }

        // replay protection: ensure nonce single-use for execution
        var replayOk = await _replay.TryMarkUsedAsync(intent.Nonce, ttl: TimeSpan.FromMinutes(10), ct);
        if (!replayOk)
        {
            throw new DomainException("Replay detected (nonce already used).");
        }

        var money = IntentTokenCodec.ToMoney(payload);
        if (money.Currency != intent.Amount.Currency || money.Amount != intent.Amount.Amount)
        {
            throw new DomainException("Token does not match server-side intent.");
        }

        var attempt = new PaymentAttempt(PaymentAttemptId.New(), intent.Id, passengerUserId, deviceId, idempotencyKey, now);
        await _attempts.AddAsync(attempt, ct);

        var passengerWallet = await _wallets.GetOrCreateUserWalletAsync(passengerUserId, intent.Amount.Currency, ct);
        var merchantWallet = await _wallets.GetOrCreateMerchantWalletAsync(intent.MerchantId, intent.Amount.Currency, ct);

        var balance = await _ledger.GetWalletBalanceAsync(passengerWallet.Id, ct);
        if (balance < intent.Amount.Amount)
        {
            attempt.MarkRejected(now, "Insufficient funds.");
            await _attempts.SaveChangesAsync(ct);
            throw new DomainException("Insufficient funds.");
        }

        var debit = new LedgerEntry(
            LedgerEntryId.New(),
            passengerWallet.Id,
            LedgerEntryType.Debit,
            intent.Amount,
            referenceType: "payment_attempt",
            referenceId: attempt.Id.Value,
            createdAt: now);

        var credit = new LedgerEntry(
            LedgerEntryId.New(),
            merchantWallet.Id,
            LedgerEntryType.Credit,
            intent.Amount,
            referenceType: "payment_attempt",
            referenceId: attempt.Id.Value,
            createdAt: now);

        await _ledger.AddAsync(debit, ct);
        await _ledger.AddAsync(credit, ct);

        intent.MarkPaid(now);
        attempt.MarkSucceeded(now, debit.Id, credit.Id);

        await _attempts.SaveChangesAsync(ct);
        await _intents.SaveChangesAsync(ct);

        return attempt;
    }
}

