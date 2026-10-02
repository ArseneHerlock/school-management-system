using BillingService.Domain.Entities;using Microsoft.EntityFrameworkCore;using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace BillingService.Infrastructure.Persistence.Configurations;
public sealed class BillingConfiguration:IEntityTypeConfiguration<Billing>{public void Configure(EntityTypeBuilder<Billing>b){b.ToTable("billings");b.HasKey(x=>x.Id);b.Property(x=>x.BillingPeriod).HasMaxLength(30).IsRequired();b.Property(x=>x.SchoolYear).HasMaxLength(20).IsRequired();b.HasIndex(x=>new{x.ChildId,x.BillingPeriod,x.SchoolYear}).IsUnique();}}
