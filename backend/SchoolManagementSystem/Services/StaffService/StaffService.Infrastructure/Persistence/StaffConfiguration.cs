using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Infrastructure.Configurations
{
    public class StaffConfiguration : IEntityTypeConfiguration<Staff>
    {
        public void Configure(EntityTypeBuilder<Staff> builder)
        {
            builder.ToTable("staff");

            builder.HasKey(x => x.StaffId);

            builder.Property(x => x.StaffCode)
                .HasMaxLength(20)
                .IsRequired();

            builder.HasIndex(x => x.StaffCode)
                .IsUnique();

            builder.Property(x => x.UserId)
                .IsRequired();

            builder.Property(x => x.FullName)
                .HasMaxLength(150)
                .IsRequired();

            builder.Property(x => x.NationalId)
                .HasMaxLength(12)
                .IsRequired();

            builder.HasIndex(x => x.NationalId)
                .IsUnique();

            builder.Property(x => x.PhoneNumber)
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(x => x.Email)
                .HasMaxLength(150)
                .IsRequired();

            builder.Property(x => x.Address)
                .HasMaxLength(300)
                .IsRequired();

            builder.Property(x => x.ProfessionalQualification)
                .HasMaxLength(200);

            builder.Property(x => x.Major)
                .HasMaxLength(150);

            builder.Property(x => x.Gender)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(x => x.ContractType)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(x => x.Status)
                .HasConversion<int>()
                .IsRequired();

            builder.HasOne(x => x.Position)
                .WithMany(x => x.Staff)
                .HasForeignKey(x => x.PositionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.Assignments)
                .WithOne(x => x.Staff)
                .HasForeignKey(x => x.StaffId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
