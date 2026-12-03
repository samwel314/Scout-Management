
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Infrastructure.Persistence.Configurations;

public sealed class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
{
    public void Configure(EntityTypeBuilder<Attendance> builder)
    {
        builder.ToTable("Attendances");

        builder.HasKey(attendance => attendance.Id);

        builder.Property(attendance => attendance.Id)
            .ValueGeneratedNever();

        builder.Property(attendance => attendance.SessionId)
            .IsRequired();

        builder.Property(attendance => attendance.ChildId)
            .IsRequired();

        builder.Property(attendance => attendance.PointsAwarded)
            .IsRequired();

        builder.Property(attendance => attendance.AttendedAt)
            .IsRequired();

        builder.HasOne(attendance => attendance.Session)
            .WithMany()
            .HasForeignKey(attendance => attendance.SessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(attendance => attendance.Child)
            .WithMany()
            .HasForeignKey(attendance => attendance.ChildId)
            .OnDelete(DeleteBehavior.Restrict);

        // A child can have only one attendance record per session.
        builder.HasIndex(attendance => new
        {
            attendance.SessionId,
            attendance.ChildId
        })
            .IsUnique()
            .HasDatabaseName("IX_Attendances_SessionId_ChildId");
    }
}