using LibraryManagement.Application.Abstractions.Persistence;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Persistence.Repositories;

internal sealed class BookRepository : IBookRepository
{
    private readonly LibraryDbContext _db;

    public BookRepository(LibraryDbContext db) => _db = db;

    public async Task<IReadOnlyList<Book>> GetCatalogAsync(
        CancellationToken cancellationToken = default) =>
        await _db.Books
            .AsNoTracking()
            .Include(book => book.Copies)
            .OrderBy(book => book.Title)
            .ToListAsync(cancellationToken);

    public Task<Book?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _db.Books
            .Include(book => book.Copies)
            .FirstOrDefaultAsync(book => book.Id == id, cancellationToken);

    public Task<BookCopy?> GetCopyByIdAsync(
        int copyId,
        CancellationToken cancellationToken = default) =>
        _db.BookCopies
            .Include(copy => copy.Book)
            .FirstOrDefaultAsync(copy => copy.Id == copyId, cancellationToken);

    public async Task<IReadOnlyList<BookCopy>> GetAvailableCopiesAsync(
        CancellationToken cancellationToken = default) =>
        await _db.BookCopies
            .AsNoTracking()
            .Include(copy => copy.Book)
            .Where(copy => copy.Status == BookCopyStatus.Available)
            .OrderBy(copy => copy.Book.Title)
            .ThenBy(copy => copy.InventoryNumber)
            .ToListAsync(cancellationToken);

    public Task<bool> IsbnExistsAsync(
        string isbn,
        int? excludeBookId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = isbn.Trim().ToUpperInvariant();

        return _db.Books.AnyAsync(
            book => book.Isbn != null &&
                    book.Isbn.ToUpper() == normalized &&
                    (!excludeBookId.HasValue || book.Id != excludeBookId.Value),
            cancellationToken);
    }

    public Task<bool> InventoryNumberExistsAsync(
        string inventoryNumber,
        int? excludeCopyId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = inventoryNumber.Trim().ToUpperInvariant();

        return _db.BookCopies.AnyAsync(
            copy => copy.InventoryNumber.ToUpper() == normalized &&
                    (!excludeCopyId.HasValue || copy.Id != excludeCopyId.Value),
            cancellationToken);
    }

    public void Add(Book book) => _db.Books.Add(book);

    public void AddCopy(BookCopy copy) => _db.BookCopies.Add(copy);

    public Task<int> CountTitlesAsync(CancellationToken cancellationToken = default) =>
        _db.Books.CountAsync(cancellationToken);

    public Task<int> CountCopiesAsync(CancellationToken cancellationToken = default) =>
        _db.BookCopies.CountAsync(cancellationToken);

    public Task<int> CountAvailableCopiesAsync(
        CancellationToken cancellationToken = default) =>
        _db.BookCopies.CountAsync(
            copy => copy.Status == BookCopyStatus.Available,
            cancellationToken);
}
