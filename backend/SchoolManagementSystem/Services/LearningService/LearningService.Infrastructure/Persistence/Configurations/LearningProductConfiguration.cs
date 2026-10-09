using LearningService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LearningService.Infrastructure.Persistence.Configurations;

public sealed class LearningProductConfiguration : IEntityTypeConfiguration<LearningProduct>
{
    public void Configure(EntityTypeBuilder<LearningProduct> b)
    {
        b.ToTable("learning_products"); b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(4000);
        b.HasIndex(x => new { x.ChildId, x.CreatedAtUtc });
        b.HasIndex(x => x.MediaId);
    }
}
