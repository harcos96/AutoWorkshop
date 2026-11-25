using AutoWorkshop.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoWorkshop.Api.Data.Configurations;

/// <summary>
/// Fluent EF Core table, relationship and index mapping for <see cref="RepairJob"/>.
/// </summary>
public sealed class RepairJobConfiguration : IEntityTypeConfiguration<RepairJob>
{
    public void Configure(EntityTypeBuilder<RepairJob> builder)
    {
        builder.ToTable("RepairJobs");

        builder.HasKey(job => job.Id);
        builder.Property(job => job.Id)
            .ValueGeneratedOnAdd();

        builder.Property(job => job.CustomerId)
            .IsRequired();

        builder.Property(job => job.LicensePlate)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(job => job.ManufactureYear)
            .IsRequired();

        builder.Property(job => job.Category)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(job => job.IssueDescription)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(job => job.Severity)
            .IsRequired();

        builder.Property(job => job.RepairLog)
            .IsRequired(false)
            .HasMaxLength(2000);

        builder.Property(job => job.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.HasOne(job => job.Customer)
            .WithMany(customer => customer.RepairJobs)
            .HasForeignKey(job => job.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(job => job.CustomerId);
        builder.HasIndex(job => job.Status);
    }
}
