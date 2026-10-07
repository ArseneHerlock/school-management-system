using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScheduleService.Domain.Entities;

namespace ScheduleService.Infrastructure.Persistence.Configurations;

public sealed class ScheduleTeacherAssignmentConfiguration : IEntityTypeConfiguration<ScheduleTeacherAssignment>
{
    public void Configure(EntityTypeBuilder<ScheduleTeacherAssignment> b)
    {
        b.ToTable("schedule_teacher_assignments"); b.HasKey(x => x.Id);
        b.Property(x => x.TeacherId).HasMaxLength(100).IsRequired(); b.Property(x => x.Subject).HasMaxLength(250);
        b.HasIndex(x => new { x.ScheduleEntryId, x.TeacherId }).IsUnique(); b.HasIndex(x => x.TeacherId);
    }
}
