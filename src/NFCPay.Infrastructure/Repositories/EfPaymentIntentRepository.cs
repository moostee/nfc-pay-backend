using Microsoft.EntityFrameworkCore;
using NFCPay.Application.Abstractions;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;
using NFCPay.Infrastructure.Persistence;

namespace NFCPay.Infrastructure.Repositories;

public sealed class EfPaymentIntentRepository : IPaymentIntentRepository
{
    private readonly NFCPayDbContext _db;

    public EfPaymentIntentRepository(NFCPayDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(PaymentIntent intent, CancellationToken ct)
        => await _db.PaymentIntents.AddAsync(intent, ct);

    public Task<PaymentIntent?> GetByIdAsync(PaymentIntentId id, CancellationToken ct)
        => _db.PaymentIntents.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<PaymentIntent?> GetByNonceAsync(string nonce, CancellationToken ct)
        => _db.PaymentIntents.FirstOrDefaultAsync(x => x.Nonce == nonce, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}

