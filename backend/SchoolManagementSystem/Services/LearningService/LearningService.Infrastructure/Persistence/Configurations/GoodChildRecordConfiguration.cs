using LearningService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LearningService.Infrastructure.Persistence.Configurations;

public sealed class GoodChildRecordConfiguration : IEntityTypeConfiguration<GoodChildRecord>
{
    public void Configure(EntityTypeBuilder<GoodChildRecord> b)
    {
        b.ToTable("good_child_records"); b.HasKey(x => x.Id);
        b.Property(x => x.TeacherComment).HasMaxLength(5000);
        b.Property(x => x.ParentFeedback).HasMaxLength(5000);
        b.HasIndex(x => new { x.ChildId, x.Year, x.Month }).IsUnique();
        b.HasMany(x => x.Flowers).WithOne(x => x.GoodChildRecord).HasForeignKey(x => x.GoodChildRecordId).OnDelete(DeleteBehavior.Restrict);
    }
}
