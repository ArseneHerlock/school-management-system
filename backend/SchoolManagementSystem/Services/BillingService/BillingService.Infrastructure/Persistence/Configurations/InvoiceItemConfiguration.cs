using BillingService.Domain.Entities;using Microsoft.EntityFrameworkCore;using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace BillingService.Infrastructure.Persistence.Configurations;
public sealed class InvoiceItemConfiguration:IEntityTypeConfiguration<InvoiceItem>{public void Configure(EntityTypeBuilder<InvoiceItem>b){b.ToTable("invoice_items");b.HasKey(x=>x.Id);b.Property(x=>x.Description).HasMaxLength(500).IsRequired();b.Property(x=>x.Quantity).HasPrecision(18,3);b.Property(x=>x.UnitPrice).HasPrecision(18,2);}}
