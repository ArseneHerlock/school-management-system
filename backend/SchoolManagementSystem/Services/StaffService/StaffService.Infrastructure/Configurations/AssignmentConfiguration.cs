using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Infrastructure.Configurations
{
    public class AssignmentConfiguration
    : IEntityTypeConfiguration<Assignment>
    {
        public void Configure(EntityTypeBuilder<Assignment> builder)
        {
            builder.ToTable("assignments");

            builder.HasKey(x => x.AssignmentId);

            builder.Property(x => x.Role)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(x => x.ClassId)
                .IsRequired();

            builder.HasIndex(x => x.StaffId);

            builder.HasIndex(x => x.ClassId);

            builder.HasOne(x => x.Staff)
                .WithMany(x => x.Assignments)
                .HasForeignKey(x => x.StaffId)
                .OnDelete(DeleteBehavior.Restrict);

            // ClassId belongs to ClassService.
            // No database FK is created here.
        }
    }
}
