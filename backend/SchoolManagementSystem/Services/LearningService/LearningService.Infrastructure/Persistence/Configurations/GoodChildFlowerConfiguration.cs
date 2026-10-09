using LearningService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LearningService.Infrastructure.Persistence.Configurations;

public sealed class GoodChildFlowerConfiguration : IEntityTypeConfiguration<GoodChildFlower>
{
    public void Configure(EntityTypeBuilder<GoodChildFlower> b)
    {
        b.ToTable("good_child_flowers"); b.HasKey(x => x.Id);
        b.Property(x => x.FlowerType).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Reason).HasMaxLength(1000);
        b.Property(x => x.RevocationReason).HasMaxLength(1000);
        b.HasIndex(x => new { x.GoodChildRecordId, x.FlowerDate, x.FlowerType });
        b.HasIndex(x => x.RedemptionKey).IsUnique().HasFilter("\"RedemptionKey\" IS NOT NULL");
    }
}
