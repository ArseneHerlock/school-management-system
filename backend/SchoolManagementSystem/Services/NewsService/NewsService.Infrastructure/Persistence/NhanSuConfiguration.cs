using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NewsService.Domain.Entities;

namespace NewsService.Infrastructure.Persistence.Configurations;

public class NhanSuConfiguration : IEntityTypeConfiguration<NhanSu>
{
    public void Configure(EntityTypeBuilder<NhanSu> builder)
    {
        builder.ToTable("nhan_sus");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).HasColumnName("id");
        builder.Property(n => n.HoTen).HasColumnName("ho_ten").HasMaxLength(200).IsRequired();
        builder.Property(n => n.Email).HasColumnName("email").HasMaxLength(200).IsRequired();
        builder.Property(n => n.ChucVu).HasColumnName("chuc_vu").HasMaxLength(200).IsRequired();

        builder.HasIndex(n => n.Email).IsUnique().HasDatabaseName("ix_nhan_sus_email");
    }
}
