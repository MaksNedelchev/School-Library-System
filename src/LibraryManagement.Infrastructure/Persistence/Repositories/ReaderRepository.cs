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

    public Task<bool> SchoolNumberExistsAsync(
        string schoolNumber,
        int? excludeReaderId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = schoolNumber.Trim().ToUpperInvariant();

        return _db.Readers.AnyAsync(
            reader => reader.SchoolNumber.ToUpper() == normalized &&
                      (!excludeReaderId.HasValue || reader.Id != excludeReaderId.Value),
            cancellationToken);
    }

    public void Add(Reader reader) => _db.Readers.Add(reader);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        _db.Readers.CountAsync(cancellationToken);
}
