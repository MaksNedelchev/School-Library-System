using LibraryManagement.Application.Models;
using LibraryManagement.Application.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Domain.Policies;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Tests.Infrastructure;

/// <summary>
/// Спринт 8 – интеграционни и регресионни тестове с реални EF Core repository-та
/// върху SQLite. Покриват интеграцията между модулите „Книги“, „Читатели“ и „Заеми“
/// и дефектите, открити при тестването на уникалността с кирилица.
/// </summary>
public sealed class Sprint8IntegrationTests : IDisposable
{
    private const string ValidIsbn = "9780306406157";

    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly LibraryDbContext _db;
    private readonly LibraryService _service;

    public Sprint8IntegrationTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new LibraryDbContext(_options);
        _db.Database.EnsureCreated();

        _service = CreateService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static LibraryService CreateService(LibraryDbContext db) =>
        new(
            new BookRepository(db),
            new ReaderRepository(db),
            new LoanRepository(db),
            new UnitOfWork(db));

    private LibraryDbContext NewContext() => new(_options);

    private static BookInput ValidBook(
        string title = "Под игото",
        string? isbn = ValidIsbn) =>
        new(title, "Иван Вазов", "Класика", isbn, 1894, "Роман.");

    private static ReaderInput ValidReader(
        string schoolNumber = "12345",
        string firstName = "Иван",
        string lastName = "Петров") =>
        new(schoolNumber, firstName, lastName, "8А", ReaderType.Student, null, true);

    [Fact]
    public async Task Regression_AddCopy_DuplicateInventoryIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected()
    {
        var book = await _service.CreateBookAsync(ValidBook());
        Assert.True(book.IsSuccess);

        var first = await _service.AddCopyAsync(book.Value, "инв-001");
        var second = await _service.AddCopyAsync(book.Value, "ИНВ-001");

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);
        Assert.Contains(second.Errors, error =>
            error.Field == nameof(BookCopyInput.InventoryNumber));

        await using var verify = NewContext();
        Assert.Equal(1, await verify.BookCopies.CountAsync());
    }

    [Fact]
    public async Task Regression_UpdateCopy_DuplicateInventoryIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected()
    {
        var book = await _service.CreateBookAsync(ValidBook());
        var first = await _service.AddCopyAsync(book.Value, "инв-001");
        var second = await _service.AddCopyAsync(book.Value, "ИНВ-002");
        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);

        var result = await _service.UpdateCopyAsync(
            second.Value,
            new BookCopyInput("ИНВ-001", BookCopyStatus.Available));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == nameof(BookCopyInput.InventoryNumber));

        await using var verify = NewContext();
        var unchanged = await verify.BookCopies.SingleAsync(copy => copy.Id == second.Value);
        Assert.Equal("ИНВ-002", unchanged.InventoryNumber);
    }

    [Fact]
    public async Task Regression_CreateReader_DuplicateSchoolNumberIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected()
    {
        var first = await _service.CreateReaderAsync(ValidReader("аб12"));
        var second = await _service.CreateReaderAsync(ValidReader("АБ12", "Мария", "Иванова"));

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);
        Assert.Contains(second.Errors, error =>
            error.Field == nameof(ReaderInput.SchoolNumber));

        await using var verify = NewContext();
        Assert.Equal(1, await verify.Readers.CountAsync());
    }

    [Fact]
    public async Task Regression_UpdateReader_DuplicateSchoolNumberIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected()
    {
        var first = await _service.CreateReaderAsync(ValidReader("аб12"));
        var second = await _service.CreateReaderAsync(ValidReader("вг34", "Мария", "Иванова"));
        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);

        var result = await _service.UpdateReaderAsync(
            second.Value,
            ValidReader("АБ12", "Мария", "Иванова"));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == nameof(ReaderInput.SchoolNumber));

        await using var verify = NewContext();
        var unchanged = await verify.Readers.SingleAsync(reader => reader.Id == second.Value);
        Assert.Equal("вг34", unchanged.SchoolNumber);
    }

    [Fact]
    public async Task EndToEndScenario_BookCopyReaderLoanAndReturn_IntegratesAllModules()
    {
        var bookResult = await _service.CreateBookAsync(ValidBook());
        Assert.True(bookResult.IsSuccess);
        var bookId = bookResult.Value;

        var firstCopy = await _service.AddCopyAsync(bookId, "ИНВ-001");
        var secondCopy = await _service.AddCopyAsync(bookId, "ИНВ-002");
        Assert.True(firstCopy.IsSuccess);
        Assert.True(secondCopy.IsSuccess);

        var readerResult = await _service.CreateReaderAsync(ValidReader());
        Assert.True(readerResult.IsSuccess);
        var readerId = readerResult.Value;

        var catalog = await _service.SearchBooksAsync("вазов");
        var catalogBook = Assert.Single(catalog);
        Assert.Equal(bookId, catalogBook.Id);
        Assert.Equal(2, catalogBook.TotalCopies);
        Assert.Equal(2, catalogBook.AvailableCopies);

        var borrow = await _service.BorrowAsync(readerId, firstCopy.Value);
        Assert.True(borrow.IsSuccess);
        var loanId = borrow.Value;

        // След заемане: наличност, заемания, читател и табло са в синхрон.
        var afterBorrowBook = Assert.Single(await _service.SearchBooksAsync("под игото"));
        Assert.Equal(1, afterBorrowBook.AvailableCopies);

        var activeLoan = Assert.Single(await _service.GetActiveLoansAsync());
        Assert.Equal(loanId, activeLoan.Id);
        Assert.Equal("Под игото", activeLoan.BookTitle);
        Assert.Equal("ИНВ-001", activeLoan.InventoryNumber);
        Assert.Equal("Иван Петров", activeLoan.ReaderName);
        Assert.False(activeLoan.IsOverdue);
        Assert.Equal(
            DateTime.UtcNow.Date.AddDays(LoanPolicy.LoanPeriodDays),
            activeLoan.DueDateUtc.Date);

        var readerDetails = await _service.GetReaderAsync(readerId);
        Assert.NotNull(readerDetails);
        var readerLoan = Assert.Single(readerDetails!.ActiveLoans);
        Assert.Equal("Под игото", readerLoan.BookTitle);
        Assert.Equal("ИНВ-001", readerLoan.InventoryNumber);

        var availableCopies = await _service.GetAvailableCopiesAsync();
        var availableCopy = Assert.Single(availableCopies);
        Assert.Equal(secondCopy.Value, availableCopy.Id);
        Assert.Equal("ИНВ-002", availableCopy.InventoryNumber);

        var stats = await _service.GetDashboardStatsAsync();
        Assert.Equal(1, stats.BookTitles);
        Assert.Equal(2, stats.TotalCopies);
        Assert.Equal(1, stats.AvailableCopies);
        Assert.Equal(1, stats.Readers);
        Assert.Equal(1, stats.ActiveLoans);
        Assert.Equal(0, stats.OverdueLoans);

        // Връщане: заемането приключва, копието се освобождава навсякъде.
        var returnResult = await _service.ReturnAsync(loanId);
        Assert.True(returnResult.IsSuccess);

        var afterReturnBook = Assert.Single(
            await _service.SearchBooksAsync("под игото", onlyAvailable: true));
        Assert.Equal(2, afterReturnBook.AvailableCopies);
        Assert.Empty(await _service.GetActiveLoansAsync());
        Assert.Equal(2, (await _service.GetAvailableCopiesAsync()).Count);

        var readerAfterReturn = await _service.GetReaderAsync(readerId);
        Assert.NotNull(readerAfterReturn);
        Assert.Empty(readerAfterReturn!.ActiveLoans);
        Assert.False(readerAfterReturn.HasOverdueLoans);

        await using var verify = NewContext();
        var storedLoan = await verify.Loans.SingleAsync(loan => loan.Id == loanId);
        Assert.Equal(LoanStatus.Returned, storedLoan.Status);
        Assert.NotNull(storedLoan.ReturnedAtUtc);
        Assert.Equal(
            BookCopyStatus.Available,
            (await verify.BookCopies.SingleAsync(copy => copy.Id == firstCopy.Value)).Status);
    }
}
