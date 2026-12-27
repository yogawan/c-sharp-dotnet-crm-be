using DotnetCrm.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotnetCrm.Data.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="Company"/> entity mapped to the <c>companies</c> table.
/// </summary>
public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("companies");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        builder.Property(c => c.Name)
            .HasColumnName("name")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Industry)
            .HasColumnName("industry")
            .HasColumnType("varchar(100)")
            .HasMaxLength(100);

        builder.Property(c => c.Email)
            .HasColumnName("email")
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.Property(c => c.Phone)
            .HasColumnName("phone")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30);

        builder.Property(c => c.Website)
            .HasColumnName("website")
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.Property(c => c.Address)
            .HasColumnName("address")
            .HasColumnType("text");

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz");
    }
}
