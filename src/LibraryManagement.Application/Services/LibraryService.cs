using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Abstractions.Persistence;
using LibraryManagement.Application.Models;
using LibraryManagement.Domain.Entities;

namespace LibraryManagement.Application.Services;

/// <summary>
/// Координира четенето на данни и прилагането на бизнес правилата.
/// На този етап (Спринт 4) реализира заявките за таблото, каталога,
/// читателите и активните заемания. Операциите по заемане и връщане
/// ще бъдат добавени тук в Спринт 5 – те отново ще минават през този клас,
/// а не директно през repository интерфейсите.
/// </summary>
public sealed class LibraryService : ILibraryService
{
    private readonly IBookRepository _books;
    private readonly IReaderRepository _readers;
    private readonly ILoanRepository _loans;

    public LibraryService(
        IBookRepository books,
        IReaderRepository readers,
        ILoanRepository loans)
    {
        _books = books;
        _readers = readers;
        _loans = loans;
    }

    public async Task<DashboardStats> GetDashboardStatsAsync(
        CancellationToken cancellationToken = default)
    {
        var bookTitles = await _books.CountTitlesAsync(cancellationToken);
        var totalCopies = await _books.CountCopiesAsync(cancellationToken);
        var availableCopies = await _books.CountAvailableCopiesAsync(cancellationToken);
        var readers = await _readers.CountAsync(cancellationToken);
        var activeLoans = await _loans.CountActiveAsync(cancellationToken);
        var overdueLoans = await _loans.CountOverdueAsync(
            DateTime.UtcNow,
            cancellationToken);

        return new DashboardStats(
            bookTitles,
            totalCopies,
            availableCopies,
            readers,
            activeLoans,
            overdueLoans);
    }

    public async Task<IReadOnlyList<BookListItem>> SearchBooksAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        var books = await _books.GetCatalogAsync(cancellationToken);

        IEnumerable<Book> filtered = books;

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();

            // Търсенето е в паметта, за да работи коректно с кирилица.
            // За MVP обем (100+ книги) това е достатъчно бързо (NFR-01).
            filtered = books.Where(book =>
                book.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                book.Author.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (book.Category?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        return filtered
            .Select(book => new BookListItem(
                book.Id,
                book.Title,
                book.Author,
                book.Category,
                book.Isbn,
                book.TotalCopies,
                book.AvailableCopies))
            .ToList();
    }

    public async Task<IReadOnlyList<ReaderListItem>> GetReadersAsync(
        CancellationToken cancellationToken = default)
    {
        var readers = await _readers.GetAllWithActiveLoansAsync(cancellationToken);

        return readers
            .Select(reader => new ReaderListItem(
                reader.Id,
                reader.SchoolNumber,
                reader.FullName,
                reader.ClassName,
                reader.Type,
                reader.ActiveLoanCount,
                reader.IsActive))
            .ToList();
    }

    public async Task<IReadOnlyList<LoanListItem>> GetActiveLoansAsync(
        CancellationToken cancellationToken = default)
    {
        var loans = await _loans.GetActiveAsync(cancellationToken);
        var now = DateTime.UtcNow;

        return loans
            .Select(loan => new LoanListItem(
                loan.Id,
                loan.BookCopyId,
                loan.ReaderId,
                loan.BookCopy.Book.Title,
                loan.BookCopy.InventoryNumber,
                loan.Reader.FullName,
                loan.Reader.SchoolNumber,
                loan.LoanDateUtc,
                loan.DueDateUtc,
                loan.IsOverdue(now),
                loan.DaysOverdue(now)))
            .ToList();
    }
}
