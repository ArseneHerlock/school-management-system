using BillingService.Application.Abstractions.Persistence;
using BillingService.Infrastructure.Persistence;
using BillingService.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace BillingService.Infrastructure;
public static class DependencyInjection
{
 public static IServiceCollection AddInfrastructure(this IServiceCollection s,IConfiguration c)
 {
  s.AddDbContext<BillingDbContext>(o=>o.UseNpgsql(c.GetConnectionString("BillingDatabase")));
  s.AddScoped<IFeeRepository,FeeRepository>();s.AddScoped<IBillingRepository,BillingRepository>();s.AddScoped<IInvoiceRepository,InvoiceRepository>();s.AddScoped<IPaymentRepository,PaymentRepository>();s.AddScoped<IRefundRepository,RefundRepository>();s.AddScoped<IUnitOfWork,UnitOfWork>();
  return s;
 }
}
