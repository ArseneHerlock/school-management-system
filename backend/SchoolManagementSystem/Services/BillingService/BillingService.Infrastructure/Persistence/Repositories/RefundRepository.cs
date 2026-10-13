using BillingService.Application.Abstractions.Persistence;
using BillingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BillingService.Infrastructure.Persistence.Repositories;

public sealed class RefundRepository(BillingDbContext db) : IRefundRepository
{
    public Task<Refund?> GetAsync(Guid id, CancellationToken ct) => db.Refunds.FindAsync([id], ct).AsTask();

    public async Task<decimal> GetCompletedAmountAsync(Guid paymentId, CancellationToken ct)
    {
        var sum = await db.Refunds
            .Where(x => x.PaymentId == paymentId && x.Status == BillingService.Domain.Enums.RefundStatus.Completed)
            .Select(x => (decimal?)x.Amount)
            .SumAsync(ct);
        return sum ?? 0m;
    }

    public async Task<IReadOnlyList<Refund>> GetAllAsync(Guid? paymentId, CancellationToken ct)
    {
        var q = db.Refunds.AsNoTracking().AsQueryable();
        if (paymentId.HasValue)
        {
            q = q.Where(x => x.PaymentId == paymentId.Value);
        }
        return await q.OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    }

    public async Task AddAsync(Refund entity, CancellationToken ct) => await db.Refunds.AddAsync(entity, ct);
}
