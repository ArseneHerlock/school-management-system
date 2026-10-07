using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScheduleService.Domain.Entities;

namespace ScheduleService.Infrastructure.Persistence.Configurations;

public sealed class ScheduleEntryConfiguration : IEntityTypeConfiguration<ScheduleEntry>
{
    public void Configure(EntityTypeBuilder<ScheduleEntry> b)
    {
        b.ToTable("schedule_entries"); b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(250).IsRequired(); b.Property(x => x.Description).HasMaxLength(4000);
        b.Property(x => x.Type).HasConversion<int>().IsRequired(); b.Property(x => x.Status).HasConversion<int>().IsRequired();
        b.Property(x => x.Date).HasColumnType("date"); b.Property(x => x.StartTime).HasColumnType("time"); b.Property(x => x.EndTime).HasColumnType("time");
        b.Property(x => x.Location).HasMaxLength(250); b.Property(x => x.ClassId).HasMaxLength(100);
        b.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired(); b.Property(x => x.CreatedByRole).HasMaxLength(50).IsRequired();
        b.Property(x => x.ApprovedByUserId).HasMaxLength(100); b.Property(x => x.RejectionReason).HasMaxLength(2000);
        b.HasIndex(x => new { x.Date, x.StartTime }); b.HasIndex(x => new { x.ClassId, x.Date }); b.HasIndex(x => new { x.Status, x.Date });
        b.HasMany(x => x.TeacherAssignments).WithOne(x => x.ScheduleEntry).HasForeignKey(x => x.ScheduleEntryId).OnDelete(DeleteBehavior.Cascade);
    }
}
