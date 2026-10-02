using BillingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace BillingService.Infrastructure.Persistence;
public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options):DbContext(options)
{
    public DbSet<Fee> Fees=>Set<Fee>();
    public DbSet<Billing> Billings=>Set<Billing>();
    public DbSet<Invoice> Invoices=>Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems=>Set<InvoiceItem>();
    public DbSet<Payment> Payments=>Set<Payment>();
    public DbSet<Refund> Refunds=>Set<Refund>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)=>modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingDbContext).Assembly);
}
