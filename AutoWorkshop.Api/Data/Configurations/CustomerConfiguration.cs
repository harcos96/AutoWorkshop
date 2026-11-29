using AutoWorkshop.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoWorkshop.Api.Data.Configurations;

// Customers tábla EF Core leképezése (hosszkorlátok megegyeznek a DTO validációval)
public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.Id);
        builder.Property(customer => customer.Id)
            .ValueGeneratedOnAdd();

        builder.Property(customer => customer.FullName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(customer => customer.Address)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(customer => customer.Email)
            .IsRequired()
            .HasMaxLength(254);

        builder.HasIndex(customer => customer.Email);
    }
}
