using LibraryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

internal sealed class BookCopyConfiguration : IEntityTypeConfiguration<BookCopy>
{
    public void Configure(EntityTypeBuilder<BookCopy> builder)
    {
        builder.ToTable("BookCopies");

        builder.HasKey(copy => copy.Id);

        builder.Property(copy => copy.InventoryNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(copy => copy.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(copy => copy.InventoryNumber).IsUnique();
        builder.HasIndex(copy => copy.Status);

        builder.HasOne(copy => copy.Book)
            .WithMany(book => book.Copies)
            .HasForeignKey(copy => copy.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(copy => copy.IsAvailable);
    }
}
