using BillingService.Application.Abstractions.Persistence;using BillingService.Domain.Entities;using Microsoft.EntityFrameworkCore;
namespace BillingService.Infrastructure.Persistence.Repositories;
public sealed class BillingRepository(BillingDbContext db):IBillingRepository
{
 public Task<Billing?>GetAsync(Guid id,CancellationToken ct)=>db.Billings.FindAsync([id],ct).AsTask();
 public Task<bool>ExistsForPeriodAsync(Guid childId,string period,string year,CancellationToken ct)=>db.Billings.AnyAsync(x=>x.ChildId==childId&&x.BillingPeriod==period&&x.SchoolYear==year&&x.Status!=BillingService.Domain.Enums.BillingStatus.Cancelled,ct);
 public async Task<IReadOnlyList<Billing>>GetAllAsync(Guid? childId,Guid? payerId,string? schoolYear,CancellationToken ct){var q=db.Billings.AsNoTracking().AsQueryable();if(childId.HasValue)q=q.Where(x=>x.ChildId==childId.Value);if(payerId.HasValue)q=q.Where(x=>x.PayerId==payerId.Value);if(!string.IsNullOrWhiteSpace(schoolYear))q=q.Where(x=>x.SchoolYear==schoolYear);return await q.OrderByDescending(x=>x.CreatedAt).ToListAsync(ct);}
 public async Task AddAsync(Billing entity,CancellationToken ct)=>await db.Billings.AddAsync(entity,ct);
}
