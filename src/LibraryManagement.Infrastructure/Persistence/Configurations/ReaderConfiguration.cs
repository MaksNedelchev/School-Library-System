using LibraryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

internal sealed class ReaderConfiguration : IEntityTypeConfiguration<Reader>
{
    public void Configure(EntityTypeBuilder<Reader> builder)
    {
        builder.ToTable("Readers");

        builder.HasKey(reader => reader.Id);

        builder.Property(reader => reader.SchoolNumber)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(reader => reader.FirstName)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(reader => reader.LastName)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(reader => reader.ClassName)
            .HasMaxLength(20);

        builder.Property(reader => reader.Email)
            .HasMaxLength(150);

        builder.Property(reader => reader.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(reader => reader.SchoolNumber).IsUnique();
        builder.HasIndex(reader => reader.LastName);

        builder.Ignore(reader => reader.FullName);
        builder.Ignore(reader => reader.ActiveLoanCount);
    }
}
