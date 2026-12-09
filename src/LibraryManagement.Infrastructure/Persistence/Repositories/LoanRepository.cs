using LibraryManagement.Application.Abstractions.Persistence;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Persistence.Repositories;

internal sealed class LoanRepository : ILoanRepository
{
    private readonly LibraryDbContext _db;

    public LoanRepository(LibraryDbContext db) => _db = db;

    public async Task<IReadOnlyList<Loan>> GetActiveAsync(
        CancellationToken cancellationToken = default) =>
        await _db.Loans
            .AsNoTracking()
            .Include(loan => loan.BookCopy)
                .ThenInclude(copy => copy.Book)
            .Include(loan => loan.Reader)
            .Where(loan => loan.Status == LoanStatus.Active)
            .OrderBy(loan => loan.DueDateUtc)
            .ThenBy(loan => loan.BookCopy.Book.Title)
            .ToListAsync(cancellationToken);

    public Task<Loan?> GetLoanByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _db.Loans
            .Include(loan => loan.BookCopy)
                .ThenInclude(copy => copy.Book)
            .Include(loan => loan.Reader)
            .FirstOrDefaultAsync(loan => loan.Id == id, cancellationToken);

    public void Add(Loan loan) => _db.Loans.Add(loan);

    public Task<int> CountActiveAsync(CancellationToken cancellationToken = default) =>
        _db.Loans.CountAsync(
            loan => loan.Status == LoanStatus.Active,
            cancellationToken);

    public Task<int> CountOverdueAsync(
        DateTime asOfUtc,
        CancellationToken cancellationToken = default)
    {
        var today = asOfUtc.Date;

        return _db.Loans.CountAsync(
            loan => loan.Status == LoanStatus.Active && loan.DueDateUtc < today,
            cancellationToken);
    }
}
