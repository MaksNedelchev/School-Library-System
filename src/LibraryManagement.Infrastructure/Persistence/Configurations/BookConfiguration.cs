using LibraryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

internal sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books");

        builder.HasKey(book => book.Id);

        builder.Property(book => book.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(book => book.Author)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(book => book.Category)
            .HasMaxLength(100);

        builder.Property(book => book.Isbn)
            .HasMaxLength(20);

        builder.Property(book => book.Description)
            .HasMaxLength(2000);

        builder.HasIndex(book => book.Title);
        builder.HasIndex(book => book.Author);

        // ISBN е незадължителен, но когато е въведен, идентифицира заглавието
        // еднозначно. SQLite позволява много NULL стойности в уникален индекс.
        builder.HasIndex(book => book.Isbn).IsUnique();

        builder.Ignore(book => book.TotalCopies);
        builder.Ignore(book => book.AvailableCopies);
    }
}
