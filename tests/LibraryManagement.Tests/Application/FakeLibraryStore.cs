using LibraryManagement.Application.Abstractions.Persistence;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Tests.Application;

/// <summary>
/// In-memory реализация на всички repository интерфейси за бързи unit тестове
/// на <c>LibraryService</c>. Пази данните в списъци и имитира уникалните индекси.
/// </summary>
internal sealed class FakeLibraryStore :
    IBookRepository,
    IReaderRepository,
    ILoanRepository,
    IUnitOfWork
{
    private int _nextBookId;
    private int _nextCopyId;
    private int _nextReaderId;
    private int _nextLoanId;

    public List<Book> Books { get; } = new();

    public List<BookCopy> Copies { get; } = new();

    public List<Reader> Readers { get; } = new();

    public List<Loan> Loans { get; } = new();

    /// <summary>Симулира конфликт при запис (например уникален индекс).</summary>
    public bool ThrowConflictOnSave { get; set; }

    public Task<IReadOnlyList<Book>> GetCatalogAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Book>>(
            Books.OrderBy(book => book.Title).ToList());

    public Task<Book?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Books.FirstOrDefault(book => book.Id == id));

    public Task<BookCopy?> GetCopyByIdAsync(
        int copyId,
        CancellationToken cancellationToken = default)
    {
        var copy = Copies.FirstOrDefault(item => item.Id == copyId);

        if (copy is not null)
        {
            copy.Book = Books.First(book => book.Id == copy.BookId);
        }

        return Task.FromResult(copy);
    }

    public Task<IReadOnlyList<BookCopy>> GetAvailableCopiesAsync(
        CancellationToken cancellationToken = default)
    {
        var available = Copies
            .Where(copy => copy.Status == BookCopyStatus.Available)
            .OrderBy(copy => copy.Book.Title)
            .ThenBy(copy => copy.InventoryNumber)
            .ToList();

        foreach (var copy in available)
        {
            copy.Book = Books.First(book => book.Id == copy.BookId);
        }

        return Task.FromResult<IReadOnlyList<BookCopy>>(available);
    }

    public Task<bool> IsbnExistsAsync(
        string isbn,
        int? excludeBookId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = isbn.Trim();

        return Task.FromResult(Books.Any(book =>
            book.Isbn is not null &&
            string.Equals(book.Isbn, normalized, StringComparison.OrdinalIgnoreCase) &&
            book.Id != excludeBookId));
    }

    public Task<bool> InventoryNumberExistsAsync(
        string inventoryNumber,
        int? excludeCopyId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = inventoryNumber.Trim();

        return Task.FromResult(Copies.Any(copy =>
            string.Equals(copy.InventoryNumber, normalized, StringComparison.OrdinalIgnoreCase) &&
            copy.Id != excludeCopyId));
    }

    public void Add(Book book)
    {
        book.Id = ++_nextBookId;
        Books.Add(book);
    }

    public void AddCopy(BookCopy copy)
    {
        copy.Id = ++_nextCopyId;
        copy.Book = Books.First(book => book.Id == copy.BookId);
        copy.Book.Copies.Add(copy);
        Copies.Add(copy);
    }

    public Task<int> CountTitlesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Books.Count);

    public Task<int> CountCopiesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Copies.Count);

    public Task<int> CountAvailableCopiesAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Copies.Count(copy => copy.Status == BookCopyStatus.Available));

    public Task<IReadOnlyList<Reader>> GetAllWithActiveLoansAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Reader>>(
            Readers.OrderBy(reader => reader.LastName).ToList());

    public Task<Reader?> GetByIdWithActiveLoansAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Readers.FirstOrDefault(reader => reader.Id == id));

    public Task<bool> SchoolNumberExistsAsync(
        string schoolNumber,
        int? excludeReaderId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = schoolNumber.Trim();

        return Task.FromResult(Readers.Any(reader =>
            string.Equals(reader.SchoolNumber, normalized, StringComparison.OrdinalIgnoreCase) &&
            reader.Id != excludeReaderId));
    }

    public void Add(Reader reader)
    {
        reader.Id = ++_nextReaderId;
        Readers.Add(reader);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Readers.Count);

    public Task<IReadOnlyList<Loan>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var active = Loans
            .Where(loan => loan.Status == LoanStatus.Active)
            .OrderBy(loan => loan.DueDateUtc)
            .ToList();

        foreach (var loan in active)
        {
            Hydrate(loan);
        }

        return Task.FromResult<IReadOnlyList<Loan>>(active);
    }

    public Task<Loan?> GetLoanByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var loan = Loans.FirstOrDefault(item => item.Id == id);

        if (loan is not null)
        {
            Hydrate(loan);
        }

        return Task.FromResult(loan);
    }

    public void Add(Loan loan)
    {
        loan.Id = ++_nextLoanId;
        Hydrate(loan);
        loan.BookCopy.Loans.Add(loan);

        if (!loan.Reader.Loans.Contains(loan))
        {
            loan.Reader.Loans.Add(loan);
        }

        Loans.Add(loan);
    }

    public Task<int> CountActiveAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Loans.Count(loan => loan.Status == LoanStatus.Active));

    public Task<int> CountOverdueAsync(
        DateTime asOfUtc,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Loans.Count(loan =>
            loan.Status == LoanStatus.Active &&
            loan.DueDateUtc < asOfUtc.Date));

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (ThrowConflictOnSave)
        {
            throw new PersistenceConflictException("Конфликт при запис.");
        }

        return Task.FromResult(0);
    }

    private void Hydrate(Loan loan)
    {
        var copy = loan.BookCopy ?? Copies.First(item => item.Id == loan.BookCopyId);
        copy.Book = Books.First(book => book.Id == copy.BookId);

        loan.BookCopy = copy;
        loan.Reader = Readers.First(reader => reader.Id == loan.ReaderId);
    }
}
