using BillingService.Domain.Entities;using Microsoft.EntityFrameworkCore;using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace BillingService.Infrastructure.Persistence.Configurations;
public sealed class RefundConfiguration:IEntityTypeConfiguration<Refund>{public void Configure(EntityTypeBuilder<Refund>b){b.ToTable("refunds");b.HasKey(x=>x.Id);b.Property(x=>x.Amount).HasPrecision(18,2);b.Property(x=>x.Reason).HasMaxLength(1000).IsRequired();}}
