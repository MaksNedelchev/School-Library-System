using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Abstractions.Persistence;
using LibraryManagement.Application.Models;
using LibraryManagement.Application.Validation;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Domain.Policies;

namespace LibraryManagement.Application.Services;

/// <summary>
/// Координира четенето и записването на данни и прилага бизнес правилата.
/// UI слоят извиква само този клас – той не познава EF Core и repository реализациите.
/// </summary>
public sealed class LibraryService : ILibraryService
{
    private readonly IBookRepository _books;
    private readonly IReaderRepository _readers;
    private readonly ILoanRepository _loans;
    private readonly IUnitOfWork _unitOfWork;

    public LibraryService(
        IBookRepository books,
        IReaderRepository readers,
        ILoanRepository loans,
        IUnitOfWork unitOfWork)
    {
        _books = books;
        _readers = readers;
        _loans = loans;
        _unitOfWork = unitOfWork;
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
        bool onlyAvailable = false,
        CancellationToken cancellationToken = default)
    {
        var books = await _books.GetCatalogAsync(cancellationToken);

        IEnumerable<Book> filtered = books;

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            // Всяка дума от заявката трябва да се среща в заглавието, автора или
            // категорията. Търсенето е в паметта, за да работи коректно с кирилица;
            // за MVP обем (100+ книги) това е достатъчно бързо (NFR-01).
            var tokens = SplitSearchTerms(searchTerm);

            filtered = filtered.Where(book => tokens.All(token =>
                book.Title.Contains(token, StringComparison.OrdinalIgnoreCase) ||
                book.Author.Contains(token, StringComparison.OrdinalIgnoreCase) ||
                (book.Category?.Contains(token, StringComparison.OrdinalIgnoreCase) ?? false)));
        }

        if (onlyAvailable)
        {
            filtered = filtered.Where(book => book.AvailableCopies > 0);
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

    public async Task<BookDetails?> GetBookAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdAsync(id, cancellationToken);

        return book is null ? null : MapBook(book);
    }

    public async Task<OperationResult<int>> CreateBookAsync(
        BookInput input,
        CancellationToken cancellationToken = default)
    {
        var validation = BookInputValidator.Validate(input);

        if (!validation.IsValid)
        {
            return OperationResult<int>.Fail(validation.Errors);
        }

        var value = validation.Value;

        if (value.Isbn is not null &&
            await _books.IsbnExistsAsync(value.Isbn, cancellationToken: cancellationToken))
        {
            return OperationResult<int>.Fail(new ValidationError(
                nameof(BookInput.Isbn),
                $"Вече има книга с ISBN {value.Isbn}."));
        }

        var book = new Book
        {
            Title = value.Title,
            Author = value.Author,
            Category = value.Category,
            Isbn = value.Isbn,
            PublishedYear = value.PublishedYear,
            Description = value.Description
        };

        _books.Add(book);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            // Друга заявка е записала същия ISBN между проверката и записа.
            return OperationResult<int>.Fail(new ValidationError(
                nameof(BookInput.Isbn),
                $"Вече има книга с ISBN {value.Isbn}."));
        }

        return OperationResult<int>.Ok(book.Id);
    }

    public async Task<OperationResult> UpdateBookAsync(
        int id,
        BookInput input,
        CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdAsync(id, cancellationToken);

        if (book is null)
        {
            return OperationResult.Fail(new ValidationError(
                string.Empty,
                "Книгата не е намерена."));
        }

        var validation = BookInputValidator.Validate(input);

        if (!validation.IsValid)
        {
            return OperationResult.Fail(validation.Errors);
        }

        var value = validation.Value;

        if (value.Isbn is not null &&
            await _books.IsbnExistsAsync(value.Isbn, id, cancellationToken))
        {
            return OperationResult.Fail(new ValidationError(
                nameof(BookInput.Isbn),
                $"Вече има друга книга с ISBN {value.Isbn}."));
        }

        book.Title = value.Title;
        book.Author = value.Author;
        book.Category = value.Category;
        book.Isbn = value.Isbn;
        book.PublishedYear = value.PublishedYear;
        book.Description = value.Description;

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            return OperationResult.Fail(new ValidationError(
                nameof(BookInput.Isbn),
                $"Вече има друга книга с ISBN {value.Isbn}."));
        }

        return OperationResult.Ok();
    }

    public async Task<OperationResult<int>> AddCopyAsync(
        int bookId,
        string inventoryNumber,
        CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdAsync(bookId, cancellationToken);

        if (book is null)
        {
            return OperationResult<int>.Fail(new ValidationError(
                string.Empty,
                "Книгата не е намерена."));
        }

        var validation = BookCopyInputValidator.Validate(
            new BookCopyInput(inventoryNumber, BookCopyStatus.Available));

        if (!validation.IsValid)
        {
            return OperationResult<int>.Fail(validation.Errors);
        }

        var value = validation.Value;

        if (await _books.InventoryNumberExistsAsync(
                value.InventoryNumber,
                cancellationToken: cancellationToken))
        {
            return OperationResult<int>.Fail(new ValidationError(
                nameof(BookCopyInput.InventoryNumber),
                $"Инвентарният номер „{value.InventoryNumber}“ вече се използва от друго копие."));
        }

        var copy = new BookCopy
        {
            BookId = bookId,
            InventoryNumber = value.InventoryNumber,
            Status = BookCopyStatus.Available
        };

        _books.AddCopy(copy);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            // Друга заявка е заела/създала същия инвентарен номер между проверката и записа.
            return OperationResult<int>.Fail(new ValidationError(
                nameof(BookCopyInput.InventoryNumber),
                $"Инвентарният номер „{value.InventoryNumber}“ вече се използва от друго копие."));
        }

        return OperationResult<int>.Ok(copy.Id);
    }

    public async Task<BookCopyDetails?> GetCopyAsync(
        int copyId,
        CancellationToken cancellationToken = default)
    {
        var copy = await _books.GetCopyByIdAsync(copyId, cancellationToken);

        return copy is null
            ? null
            : new BookCopyDetails(
                copy.Id,
                copy.BookId,
                copy.Book.Title,
                copy.InventoryNumber,
                copy.Status);
    }

    public async Task<OperationResult> UpdateCopyAsync(
        int copyId,
        BookCopyInput input,
        CancellationToken cancellationToken = default)
    {
        var copy = await _books.GetCopyByIdAsync(copyId, cancellationToken);

        if (copy is null)
        {
            return OperationResult.Fail(new ValidationError(
                string.Empty,
                "Копието не е намерено."));
        }

        if (copy.Status == BookCopyStatus.OnLoan)
        {
            return OperationResult.Fail(new ValidationError(
                nameof(BookCopyInput.Status),
                "Заето копие не може да се редактира, докато не бъде върнато."));
        }

        var validation = BookCopyInputValidator.Validate(input);

        if (!validation.IsValid)
        {
            return OperationResult.Fail(validation.Errors);
        }

        var value = validation.Value;

        if (await _books.InventoryNumberExistsAsync(
                value.InventoryNumber,
                copyId,
                cancellationToken))
        {
            return OperationResult.Fail(new ValidationError(
                nameof(BookCopyInput.InventoryNumber),
                $"Инвентарният номер „{value.InventoryNumber}“ вече се използва от друго копие."));
        }

        copy.InventoryNumber = value.InventoryNumber;

        if (copy.Status != value.Status)
        {
            copy.ChangeStatus(value.Status);
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            return OperationResult.Fail(new ValidationError(
                nameof(BookCopyInput.InventoryNumber),
                $"Инвентарният номер „{value.InventoryNumber}“ вече се използва от друго копие."));
        }

        return OperationResult.Ok();
    }

    public async Task<IReadOnlyList<ReaderListItem>> GetReadersAsync(
        CancellationToken cancellationToken = default)
    {
        var readers = await _readers.GetAllWithActiveLoansAsync(cancellationToken);
        var now = DateTime.UtcNow;

        return readers
            .Select(reader => new ReaderListItem(
                reader.Id,
                reader.SchoolNumber,
                reader.FullName,
                reader.ClassName,
                reader.Type,
                reader.ActiveLoanCount,
                reader.CountOverdueLoans(now),
                reader.IsActive))
            .ToList();
    }

    public async Task<ReaderDetails?> GetReaderAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var reader = await _readers.GetByIdWithActiveLoansAsync(id, cancellationToken);

        return reader is null ? null : MapReader(reader);
    }

    public async Task<OperationResult<int>> CreateReaderAsync(
        ReaderInput input,
        CancellationToken cancellationToken = default)
    {
        var validation = ReaderInputValidator.Validate(input);

        if (!validation.IsValid)
        {
            return OperationResult<int>.Fail(validation.Errors);
        }

        var value = validation.Value;

        if (await _readers.SchoolNumberExistsAsync(
                value.SchoolNumber,
                cancellationToken: cancellationToken))
        {
            return OperationResult<int>.Fail(new ValidationError(
                nameof(ReaderInput.SchoolNumber),
                $"Училищен номер „{value.SchoolNumber}“ вече е регистриран."));
        }

        var reader = new Reader
        {
            SchoolNumber = value.SchoolNumber,
            FirstName = value.FirstName,
            LastName = value.LastName,
            ClassName = value.ClassName,
            Type = value.Type,
            Email = value.Email,
            IsActive = value.IsActive
        };

        _readers.Add(reader);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            // Друга заявка е регистрирала същия училищен номер между проверката и записа.
            return OperationResult<int>.Fail(new ValidationError(
                nameof(ReaderInput.SchoolNumber),
                $"Училищен номер „{value.SchoolNumber}“ вече е регистриран."));
        }

        return OperationResult<int>.Ok(reader.Id);
    }

    public async Task<OperationResult> UpdateReaderAsync(
        int id,
        ReaderInput input,
        CancellationToken cancellationToken = default)
    {
        var reader = await _readers.GetByIdWithActiveLoansAsync(id, cancellationToken);

        if (reader is null)
        {
            return OperationResult.Fail(new ValidationError(
                string.Empty,
                "Читателят не е намерен."));
        }

        var validation = ReaderInputValidator.Validate(input);

        if (!validation.IsValid)
        {
            return OperationResult.Fail(validation.Errors);
        }

        var value = validation.Value;

        if (await _readers.SchoolNumberExistsAsync(
                value.SchoolNumber,
                id,
                cancellationToken))
        {
            return OperationResult.Fail(new ValidationError(
                nameof(ReaderInput.SchoolNumber),
                $"Училищен номер „{value.SchoolNumber}“ вече е регистриран от друг читател."));
        }

        if (!value.IsActive && reader.ActiveLoanCount > 0)
        {
            return OperationResult.Fail(new ValidationError(
                nameof(ReaderInput.IsActive),
                "Читател с активни заемания не може да бъде деактивиран."));
        }

        reader.SchoolNumber = value.SchoolNumber;
        reader.FirstName = value.FirstName;
        reader.LastName = value.LastName;
        reader.ClassName = value.ClassName;
        reader.Type = value.Type;
        reader.Email = value.Email;
        reader.ChangeActiveStatus(value.IsActive);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            return OperationResult.Fail(new ValidationError(
                nameof(ReaderInput.SchoolNumber),
                $"Училищен номер „{value.SchoolNumber}“ вече е регистриран от друг читател."));
        }

        return OperationResult.Ok();
    }

    public async Task<IReadOnlyList<LoanListItem>> GetActiveLoansAsync(
        string? searchTerm = null,
        bool onlyOverdue = false,
        CancellationToken cancellationToken = default)
    {
        var loans = await _loans.GetActiveAsync(cancellationToken);
        var now = DateTime.UtcNow;

        IEnumerable<Loan> filtered = loans;

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var tokens = SplitSearchTerms(searchTerm);

            filtered = filtered.Where(loan => tokens.All(token =>
                loan.BookCopy.Book.Title.Contains(token, StringComparison.OrdinalIgnoreCase) ||
                loan.BookCopy.InventoryNumber.Contains(token, StringComparison.OrdinalIgnoreCase) ||
                loan.Reader.FullName.Contains(token, StringComparison.OrdinalIgnoreCase) ||
                loan.Reader.SchoolNumber.Contains(token, StringComparison.OrdinalIgnoreCase)));
        }

        if (onlyOverdue)
        {
            filtered = filtered.Where(loan => loan.IsOverdue(now));
        }

        return filtered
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

    public async Task<IReadOnlyList<AvailableCopyItem>> GetAvailableCopiesAsync(
        CancellationToken cancellationToken = default)
    {
        var copies = await _books.GetAvailableCopiesAsync(cancellationToken);

        return copies
            .Select(copy => new AvailableCopyItem(
                copy.Id,
                copy.Book.Title,
                copy.Book.Author,
                copy.InventoryNumber))
            .ToList();
    }

    public async Task<OperationResult<int>> BorrowAsync(
        int readerId,
        int bookCopyId,
        CancellationToken cancellationToken = default)
    {
        var reader = await _readers.GetByIdWithActiveLoansAsync(readerId, cancellationToken);

        if (reader is null)
        {
            return OperationResult<int>.Fail(new ValidationError(
                "ReaderId",
                "Читателят не е намерен."));
        }

        if (!reader.IsActive)
        {
            return OperationResult<int>.Fail(new ValidationError(
                "ReaderId",
                "Неактивен читател не може да заема книги."));
        }

        var now = DateTime.UtcNow;

        if (reader.HasOverdueLoans(now))
        {
            return OperationResult<int>.Fail(new ValidationError(
                "ReaderId",
                "Читателят има просрочено заемане и не може да заеме нова книга. " +
                "Върнете просрочената книга първо."));
        }

        var copy = await _books.GetCopyByIdAsync(bookCopyId, cancellationToken);

        if (copy is null)
        {
            return OperationResult<int>.Fail(new ValidationError(
                "BookCopyId",
                "Екземплярът не е намерен."));
        }

        if (!copy.IsAvailable)
        {
            return OperationResult<int>.Fail(new ValidationError(
                "BookCopyId",
                $"Екземпляр „{copy.InventoryNumber}“ не е наличен. Изберете свободно копие."));
        }

        if (!reader.CanBorrowMore())
        {
            return OperationResult<int>.Fail(new ValidationError(
                "ReaderId",
                $"Читателят вече има {LoanPolicy.MaxActiveLoansPerReader} активни заемания. " +
                "Върнете книга, преди да заемете нова."));
        }

        var loan = Loan.Create(readerId, bookCopyId, now);

        copy.MarkAsLoaned();
        _loans.Add(loan);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            // Например ако друга заявка е заела същото копие между проверката и записа.
            return OperationResult<int>.Fail(new ValidationError(
                "BookCopyId",
                "Екземплярът току-що беше зает от друг потребител. Изберете друг свободен екземпляр."));
        }

        return OperationResult<int>.Ok(loan.Id);
    }

    public async Task<OperationResult> ReturnAsync(
        int loanId,
        CancellationToken cancellationToken = default)
    {
        var loan = await _loans.GetLoanByIdAsync(loanId, cancellationToken);

        if (loan is null)
        {
            return OperationResult.Fail(new ValidationError(
                string.Empty,
                "Заемането не е намерено."));
        }

        if (!loan.IsActive)
        {
            return OperationResult.Fail(new ValidationError(
                string.Empty,
                "Заемането вече е приключено."));
        }

        loan.MarkReturned(DateTime.UtcNow);
        loan.BookCopy.MarkAsReturned();

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            // Например друга заявка вече е върнала същото заемане.
            return OperationResult.Fail(new ValidationError(
                string.Empty,
                "Заемането вече е върнато или е променено от друг потребител."));
        }

        return OperationResult.Ok();
    }

    private static string[] SplitSearchTerms(string searchTerm) =>
        searchTerm
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static BookDetails MapBook(Book book) =>
        new(
            book.Id,
            book.Title,
            book.Author,
            book.Category,
            book.Isbn,
            book.PublishedYear,
            book.Description,
            book.CreatedAtUtc,
            book.Copies
                .OrderBy(copy => copy.InventoryNumber, StringComparer.OrdinalIgnoreCase)
                .Select(copy => new BookCopyItem(
                    copy.Id,
                    copy.InventoryNumber,
                    copy.Status,
                    copy.Status == BookCopyStatus.OnLoan,
                    copy.AddedAtUtc))
                .ToList());

    private static ReaderDetails MapReader(Reader reader)
    {
        var now = DateTime.UtcNow;

        var activeLoans = reader.Loans
            .Where(loan => loan.Status == LoanStatus.Active)
            .OrderBy(loan => loan.DueDateUtc)
            .Select(loan => new ReaderLoanItem(
                loan.Id,
                loan.BookCopy.Book.Title,
                loan.BookCopy.InventoryNumber,
                loan.LoanDateUtc,
                loan.DueDateUtc,
                loan.IsOverdue(now),
                loan.DaysOverdue(now)))
            .ToList();

        return new ReaderDetails(
            reader.Id,
            reader.SchoolNumber,
            reader.FirstName,
            reader.LastName,
            reader.ClassName,
            reader.Type,
            reader.Email,
            reader.IsActive,
            reader.RegisteredAtUtc,
            activeLoans);
    }
}
