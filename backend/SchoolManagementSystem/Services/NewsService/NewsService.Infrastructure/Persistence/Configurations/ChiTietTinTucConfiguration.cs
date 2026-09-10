using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NewsService.Domain.Entities;

namespace NewsService.Infrastructure.Persistence.Configurations;

public class ChiTietTinTucConfiguration : IEntityTypeConfiguration<ChiTietTinTuc>
{
    public void Configure(EntityTypeBuilder<ChiTietTinTuc> builder)
    {
        builder.ToTable("chi_tiet_tin_tucs");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.TinTucId).HasColumnName("tin_tuc_id").IsRequired();
        builder.Property(c => c.NoiDung).HasColumnName("noi_dung").IsRequired()
            .HasColumnType("text");
    }
}
