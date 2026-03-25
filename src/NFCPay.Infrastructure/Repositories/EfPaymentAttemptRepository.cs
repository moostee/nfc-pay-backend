using Microsoft.EntityFrameworkCore;
using NFCPay.Application.Abstractions;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;
using NFCPay.Infrastructure.Persistence;

namespace NFCPay.Infrastructure.Repositories;

public sealed class EfPaymentAttemptRepository : IPaymentAttemptRepository
{
    private readonly NFCPayDbContext _db;

    public EfPaymentAttemptRepository(NFCPayDbContext db)
    {
        _db = db;
    }

    public Task<PaymentAttempt?> GetByPassengerAndIdempotencyKeyAsync(UserId passengerUserId, string idempotencyKey, CancellationToken ct)
        => _db.PaymentAttempts.FirstOrDefaultAsync(x => x.PassengerUserId == passengerUserId && x.IdempotencyKey == idempotencyKey, ct);

    public async Task AddAsync(PaymentAttempt attempt, CancellationToken ct)
        => await _db.PaymentAttempts.AddAsync(attempt, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}

