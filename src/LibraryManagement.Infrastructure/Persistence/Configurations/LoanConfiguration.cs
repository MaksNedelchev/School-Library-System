using LibraryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

internal sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans");

        builder.HasKey(loan => loan.Id);

        builder.Property(loan => loan.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(loan => new { loan.Status, loan.DueDateUtc });
        builder.HasIndex(loan => loan.ReaderId);

        // Едно копие може да участва само в едно активно заемане.
        // Филтрираният уникален индекс пази това и на ниво база данни,
        // дори ако две заявки пристигнат едновременно.
        builder.HasIndex(loan => loan.BookCopyId)
            .IsUnique()
            .HasFilter("\"Status\" = 'Active'");

        // Историята не трябва да се губи при изтриване на читател или копие.
        // Затова връзките са Restrict – изтриването се прави съзнателно от услугата.
        builder.HasOne(loan => loan.BookCopy)
            .WithMany(copy => copy.Loans)
            .HasForeignKey(loan => loan.BookCopyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(loan => loan.Reader)
            .WithMany(reader => reader.Loans)
            .HasForeignKey(loan => loan.ReaderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(loan => loan.IsActive);
    }
}
