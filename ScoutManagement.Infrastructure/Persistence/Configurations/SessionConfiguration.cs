
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Infrastructure.Persistence.Configurations;

public sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("Sessions");

        builder.HasKey(session => session.Id);

        builder.Property(session => session.Id)
            .ValueGeneratedNever();

        builder.Property(session => session.StageId)
            .IsRequired();

        builder.Property(session => session.SessionDate)
            .IsRequired();

        builder.Property(session => session.StartedAt)
            .IsRequired();

        builder.Property(session => session.CompletedAt)
            .IsRequired(false);

        builder.Property(session => session.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.HasOne(session => session.Stage)
            .WithMany()
            .HasForeignKey(session => session.StageId)
            .OnDelete(DeleteBehavior.Restrict);

        // One session per sector per calendar day.
        builder.HasIndex(session => new
        {
            session.StageId,
            session.SessionDate
        })
            .IsUnique()
            .HasDatabaseName("IX_Sessions_StageId_SessionDate");

        // Only one Running session per sector at any time.
        builder.HasIndex(session => session.StageId)
            .IsUnique()
            .HasFilter("[Status] = 1")
            .HasDatabaseName("IX_Sessions_StageId_Running");
    }

}
