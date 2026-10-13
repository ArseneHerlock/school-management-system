using BillingService.Application.Abstractions.Persistence;
using BillingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BillingService.Infrastructure.Persistence.Repositories;

public sealed class FeeRepository(BillingDbContext db) : IFeeRepository
{
    public Task<Fee?> GetAsync(Guid id, CancellationToken ct) => db.Fees.FindAsync([id], ct).AsTask();

    public async Task<IReadOnlyList<Fee>> GetActiveAsync(string? year, CancellationToken ct)
    {
        var q = db.Fees.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(year))
        {
            q = q.Where(x => x.SchoolYear == year);
        }
        return await q.ToListAsync(ct);
    }

    public async Task AddAsync(Fee entity, CancellationToken ct) => await db.Fees.AddAsync(entity, ct);
}
