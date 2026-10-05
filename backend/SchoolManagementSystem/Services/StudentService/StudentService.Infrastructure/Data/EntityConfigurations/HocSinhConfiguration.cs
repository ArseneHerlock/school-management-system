using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StudentService.Domain.Entities;

namespace StudentService.Infrastructure.Data.EntityConfigurations;

public class HocSinhConfiguration : IEntityTypeConfiguration<HocSinh>
{
    public void Configure(EntityTypeBuilder<HocSinh> builder)
    {
        builder.ToTable("HocSinh");

        var idConverter = new ValueConverter<string, Guid>(
            v => ConvertToGuid(v),
            g => g.ToString());

        var lopIdConverter = new ValueConverter<string?, Guid>(
            v => ConvertLopIdToGuid(v),
            g => ConvertGuidToLopId(g));

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .HasColumnType("uuid")
            .HasConversion(idConverter);

        builder.Property(s => s.TenHocSinh)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(s => s.GioiTinh)
            .HasMaxLength(20);

        builder.Property(s => s.DiaChi)
            .HasMaxLength(250);

        builder.Property(s => s.LopId)
            .HasColumnType("uuid")
            .HasConversion(lopIdConverter);

        builder.Property(s => s.TrangThaiHoc)
            .HasMaxLength(50);

        builder.Property(s => s.CreatedAt)
            .IsRequired();
    }

    private static Guid ConvertToGuid(string v)
    {
        return Guid.TryParse(v, out var g) ? g : Guid.NewGuid();
    }

    private static Guid ConvertLopIdToGuid(string? v)
    {
        return !string.IsNullOrWhiteSpace(v) && Guid.TryParse(v, out var g) ? g : Guid.Empty;
    }

    private static string? ConvertGuidToLopId(Guid g)
    {
        return g == Guid.Empty ? null : g.ToString();
    }
}
