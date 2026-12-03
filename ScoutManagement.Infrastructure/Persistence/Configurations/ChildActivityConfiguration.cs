
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Infrastructure.Persistence.Configurations;

public sealed class ChildActivityConfiguration : IEntityTypeConfiguration<ChildActivity>
{
    public void Configure(EntityTypeBuilder<ChildActivity> builder)
    {
        builder.ToTable("ChildActivities");

        builder.HasKey(childActivity => childActivity.Id);

        builder.Property(childActivity => childActivity.Id)
            .ValueGeneratedNever();

        builder.Property(childActivity => childActivity.SessionId)
            .IsRequired();

        builder.Property(childActivity => childActivity.ChildId)
            .IsRequired();

        builder.Property(childActivity => childActivity.ActivityId)
            .IsRequired();

        builder.Property(childActivity => childActivity.PointsAwarded)
            .IsRequired();

        builder.Property(childActivity => childActivity.RecordedAt)
            .IsRequired();

        builder.HasOne(childActivity => childActivity.Session)
            .WithMany()
            .HasForeignKey(childActivity => childActivity.SessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(childActivity => childActivity.Child)
            .WithMany()
            .HasForeignKey(childActivity => childActivity.ChildId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(childActivity => childActivity.Activity)
            .WithMany()
            .HasForeignKey(childActivity => childActivity.ActivityId)
            .OnDelete(DeleteBehavior.Restrict);

        // Supports querying a child's activities within a session.
        builder.HasIndex(childActivity => new
        {
            childActivity.SessionId,
            childActivity.ChildId
        })
            .HasDatabaseName("IX_ChildActivities_SessionId_ChildId");
    }
}