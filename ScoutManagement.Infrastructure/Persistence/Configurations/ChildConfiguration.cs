
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Infrastructure.Persistence.Configurations;

public sealed class ChildConfiguration : IEntityTypeConfiguration<Child>
{
    public void Configure(EntityTypeBuilder<Child> builder)
    {
        builder.ToTable("Children");

        builder.HasKey(child => child.Id);

        builder.Property(child => child.Id)
            .ValueGeneratedNever();

        builder.Property(child => child.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(child => child.Address)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(child => child.SchoolStage)
            .IsRequired();

        builder.Property(child => child.DateOfBirth)
            .IsRequired(false);

        builder.Property(child => child.PersonalPhoneNumber)
            .HasMaxLength(11);

        builder.Property(child => child.GuardianPhoneNumber)
            .HasMaxLength(11);

        builder.Property(child => child.Notes)
            .HasMaxLength(500);

        builder.HasOne(child => child.Stage)
            .WithMany()
            .HasForeignKey(child => child.StageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(child => child.StageId);
    }
}
