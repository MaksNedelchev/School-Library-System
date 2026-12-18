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

    public async Task<bool> IsbnExistsAsync(
        string isbn,
        int? excludeBookId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = isbn.Trim();

        // Сравнението се прави в паметта с .NET OrdinalIgnoreCase, защото
        // SQLite upper()/NOCASE обръщат само ASCII букви. Така „ISBN“ дубликати
        // с кирилица или друг Unicode регистър се откриват надеждно.
        var candidates = await _db.Books
            .AsNoTracking()
            .Where(book => book.Isbn != null)
            .Select(book => new { book.Id, book.Isbn })
            .ToListAsync(cancellationToken);

        return candidates.Any(book =>
            (!excludeBookId.HasValue || book.Id != excludeBookId.Value) &&
            string.Equals(book.Isbn, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<bool> InventoryNumberExistsAsync(
        string inventoryNumber,
        int? excludeCopyId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = inventoryNumber.Trim();

        // Виж бележката при ISBN: сравнението е в .NET, за да работи с кирилица.
        var candidates = await _db.BookCopies
            .AsNoTracking()
            .Select(copy => new { copy.Id, copy.InventoryNumber })
            .ToListAsync(cancellationToken);

        return candidates.Any(copy =>
            (!excludeCopyId.HasValue || copy.Id != excludeCopyId.Value) &&
            string.Equals(copy.InventoryNumber, normalized, StringComparison.OrdinalIgnoreCase));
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
