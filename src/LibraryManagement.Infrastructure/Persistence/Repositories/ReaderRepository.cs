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

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        _db.Readers.CountAsync(cancellationToken);
}
