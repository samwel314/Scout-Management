
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Infrastructure.Persistence.Configurations;

public sealed class ActivityConfiguration : IEntityTypeConfiguration<Activity>
{
    public void Configure(EntityTypeBuilder<Activity> builder)
    {
        builder.ToTable("Activities");

        builder.HasKey(activity => activity.Id);

        builder.Property(activity => activity.Id)
            .ValueGeneratedNever();

        builder.Property(activity => activity.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(activity => activity.Points)
            .IsRequired();

        builder.Property(activity => activity.IsActive)
            .IsRequired();

        builder.HasIndex(activity => activity.Name)
            .IsUnique()
            .HasDatabaseName("IX_Activities_Name");
    }
}
