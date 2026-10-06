using BillingService.Application.Abstractions.Persistence;using BillingService.Domain.Entities;using Microsoft.EntityFrameworkCore;
namespace BillingService.Infrastructure.Persistence.Repositories;
public sealed class PaymentRepository(BillingDbContext db):IPaymentRepository
{
 public Task<Payment?>GetByIdempotencyKeyAsync(string key,CancellationToken ct)=>db.Payments.SingleOrDefaultAsync(x=>x.IdempotencyKey==key,ct);
 public Task<Payment?>GetAsync(Guid id,CancellationToken ct)=>db.Payments.FindAsync([id],ct).AsTask();
 public async Task<IReadOnlyList<Payment>>GetAllAsync(Guid? invoiceId,CancellationToken ct){var q=db.Payments.AsNoTracking().AsQueryable();if(invoiceId.HasValue)q=q.Where(x=>x.InvoiceId==invoiceId.Value);return await q.OrderByDescending(x=>x.CreatedAt).ToListAsync(ct);}
 public Task<decimal>GetSuccessfulAmountAsync(Guid paymentId,CancellationToken ct)=>db.Payments.Where(x=>x.Id==paymentId&&x.Status==BillingService.Domain.Enums.PaymentStatus.Succeeded).Select(x=>(decimal?)x.Amount).FirstOrDefaultAsync(ct).ContinueWith(t=>t.Result??0m,ct);
 public async Task AddAsync(Payment entity,CancellationToken ct)=>await db.Payments.AddAsync(entity,ct);
}
