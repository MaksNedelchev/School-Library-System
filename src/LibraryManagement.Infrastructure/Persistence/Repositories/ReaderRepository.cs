using LibraryManagement.Application.Abstractions.Persistence;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Persistence.Repositories;

internal sealed class ReaderRepository : IReaderRepository
{
    private readonly LibraryDbContext _db;

    public ReaderRepository(LibraryDbContext db) => _db = db;

    public async Task<IReadOnlyList<Reader>> GetAllWithActiveLoansAsync(
        CancellationToken cancellationToken = default) =>
        await _db.Readers
            .AsNoTracking()
            .Include(reader => reader.Loans.Where(loan => loan.Status == LoanStatus.Active))
            .OrderBy(reader => reader.LastName)
            .ThenBy(reader => reader.FirstName)
            .ToListAsync(cancellationToken);

    public Task<Reader?> GetByIdWithActiveLoansAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _db.Readers
            .Include(reader => reader.Loans.Where(loan => loan.Status == LoanStatus.Active))
                .ThenInclude(loan => loan.BookCopy)
                    .ThenInclude(copy => copy.Book)
            .FirstOrDefaultAsync(reader => reader.Id == id, cancellationToken);

    public async Task<bool> SchoolNumberExistsAsync(
        string schoolNumber,
        int? excludeReaderId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = schoolNumber.Trim();

        // Сравнението е в .NET, защото SQLite upper() обръща само ASCII букви
        // и не открива дубликати на училищни номера с кирилица в различен регистър.
        var candidates = await _db.Readers
            .AsNoTracking()
            .Select(reader => new { reader.Id, reader.SchoolNumber })
            .ToListAsync(cancellationToken);

        return candidates.Any(reader =>
            (!excludeReaderId.HasValue || reader.Id != excludeReaderId.Value) &&
            string.Equals(reader.SchoolNumber, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public void Add(Reader reader) => _db.Readers.Add(reader);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        _db.Readers.CountAsync(cancellationToken);
}
