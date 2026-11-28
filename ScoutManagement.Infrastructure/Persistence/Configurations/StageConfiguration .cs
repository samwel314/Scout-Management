using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScoutManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Infrastructure.Persistence.Configurations
{
    public sealed class StageConfiguration : IEntityTypeConfiguration<Stage>
    {
        public void Configure(EntityTypeBuilder<Stage> builder)
        {
            builder.ToTable("Stages");

            builder.HasKey(stage => stage.Id);

            builder.Property(stage => stage.Id)
                .ValueGeneratedNever();

            builder.Property(stage => stage.Name).HasMaxLength(100)
                .IsRequired();
        }
    }
}

