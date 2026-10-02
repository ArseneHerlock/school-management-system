using BillingService.Application.Abstractions.Persistence;
namespace BillingService.Infrastructure.Persistence;
public sealed class UnitOfWork(BillingDbContext db):IUnitOfWork{public Task<int>SaveChangesAsync(CancellationToken ct)=>db.SaveChangesAsync(ct);}
