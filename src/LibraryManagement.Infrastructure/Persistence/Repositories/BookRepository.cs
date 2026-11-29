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
