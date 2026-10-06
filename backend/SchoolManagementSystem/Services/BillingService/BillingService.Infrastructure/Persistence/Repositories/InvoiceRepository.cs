using BillingService.Application.Abstractions.Persistence;using BillingService.Domain.Entities;using Microsoft.EntityFrameworkCore;
namespace BillingService.Infrastructure.Persistence.Repositories;
public sealed class InvoiceRepository(BillingDbContext db):IInvoiceRepository
{
 public Task<Invoice?>GetAsync(Guid id,CancellationToken ct)=>db.Invoices.Include(x=>x.Items).SingleOrDefaultAsync(x=>x.Id==id,ct);
 public async Task<IReadOnlyList<Invoice>>GetAllAsync(Guid? childId,Guid? payerId,string? status,CancellationToken ct){var q=db.Invoices.AsNoTracking().Include(x=>x.Items).AsQueryable();if(childId.HasValue)q=q.Where(x=>x.ChildId==childId.Value);if(payerId.HasValue)q=q.Where(x=>x.PayerId==payerId.Value);if(!string.IsNullOrWhiteSpace(status))q=q.Where(x=>x.Status.ToString()==status);return await q.OrderByDescending(x=>x.IssueDate).ThenByDescending(x=>x.CreatedAt).ToListAsync(ct);}
 public Task<bool>ExistsByNumberAsync(string number,CancellationToken ct)=>db.Invoices.AnyAsync(x=>x.InvoiceNumber==number,ct);
 public async Task AddAsync(Invoice entity,CancellationToken ct)=>await db.Invoices.AddAsync(entity,ct);
}
