using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Infrastructure.Configurations
{
    public class PositionConfiguration : IEntityTypeConfiguration<Position>
    {
        public void Configure(EntityTypeBuilder<Position> builder)
        {
            builder.ToTable("positions");

            builder.HasKey(x => x.PositionId);

            builder.Property(x => x.PositionCode)
                .HasMaxLength(50)
                .IsRequired();

            builder.HasIndex(x => x.PositionCode)
                .IsUnique();

            builder.Property(x => x.PositionName)
                .HasMaxLength(100)
                .IsRequired();

            builder.Property(x => x.Description)
                .HasMaxLength(500);

            builder.Property(x => x.IsActive)
                .IsRequired();
        }
    }
}
