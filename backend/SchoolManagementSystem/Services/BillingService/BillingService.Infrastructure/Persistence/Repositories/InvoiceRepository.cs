using BillingService.Application.Abstractions.Persistence;using BillingService.Domain.Entities;using Microsoft.EntityFrameworkCore;
namespace BillingService.Infrastructure.Persistence.Repositories;
public sealed class InvoiceRepository(BillingDbContext db):IInvoiceRepository
{
 public Task<Invoice?>GetAsync(Guid id,CancellationToken ct)=>db.Invoices.Include(x=>x.Items).SingleOrDefaultAsync(x=>x.Id==id,ct);
 public Task<bool>ExistsByNumberAsync(string number,CancellationToken ct)=>db.Invoices.AnyAsync(x=>x.InvoiceNumber==number,ct);
 public async Task AddAsync(Invoice entity,CancellationToken ct)=>await db.Invoices.AddAsync(entity,ct);
}
