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
/// Интеграционни тестове с реални EF Core repository-та върху SQLite в паметта.
/// Проверяват, че данните наистина се записват и че уникалните индекси работят.
/// </summary>
public sealed class LibraryServiceIntegrationTests : IDisposable
{
    private const string ValidIsbn = "9780306406157";

    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly LibraryDbContext _db;
    private readonly LibraryService _service;

    public LibraryServiceIntegrationTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new LibraryDbContext(_options);
        _db.Database.EnsureCreated();

        _service = new LibraryService(
            new BookRepository(_db),
            new ReaderRepository(_db),
            new LoanRepository(_db),
            new UnitOfWork(_db));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static BookInput ValidBook(string? isbn = ValidIsbn) =>
        new("Под игото", "Иван Вазов", "Класика", isbn, 1894, null);

    private static ReaderInput ValidReader(string schoolNumber = "12345") =>
        new(schoolNumber, "Иван", "Петров", "8А", ReaderType.Student, null, true);

    private LibraryDbContext NewContext() => new(_options);

    [Fact]
    public async Task CreateBookAndCopy_PersistsBothRecords()
    {
        var bookResult = await _service.CreateBookAsync(ValidBook());
        Assert.True(bookResult.IsSuccess);

        var copyResult = await _service.AddCopyAsync(bookResult.Value, "ИНВ-001");
        Assert.True(copyResult.IsSuccess);

        await using var verify = NewContext();

        var book = await verify.Books.SingleAsync();
        var copy = await verify.BookCopies.SingleAsync();

        Assert.Equal("Под игото", book.Title);
        Assert.Equal(ValidIsbn, book.Isbn);
        Assert.Equal("ИНВ-001", copy.InventoryNumber);
        Assert.Equal(book.Id, copy.BookId);
        Assert.Equal(BookCopyStatus.Available, copy.Status);
    }

    [Fact]
    public async Task CreateReader_PersistsReader()
    {
        var result = await _service.CreateReaderAsync(ValidReader());

        Assert.True(result.IsSuccess);

        await using var verify = NewContext();
        var reader = await verify.Readers.SingleAsync();

        Assert.Equal("12345", reader.SchoolNumber);
        Assert.Equal("Иван", reader.FirstName);
        Assert.True(reader.IsActive);
    }

    [Fact]
    public async Task CreateBook_WithDuplicateIsbn_IsRejected()
    {
        var first = await _service.CreateBookAsync(ValidBook());
        var second = await _service.CreateBookAsync(ValidBook() with { Title = "Друга" });

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);

        await using var verify = NewContext();
        Assert.Equal(1, await verify.Books.CountAsync());
    }

    [Fact]
    public async Task AddCopy_WithDuplicateInventoryNumber_IsRejected()
    {
        var book = await _service.CreateBookAsync(ValidBook());
        var first = await _service.AddCopyAsync(book.Value, "ИНВ-001");
        var second = await _service.AddCopyAsync(book.Value, "инв-001");

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);

        await using var verify = NewContext();
        Assert.Equal(1, await verify.BookCopies.CountAsync());
    }

    [Fact]
    public async Task CreateReader_WithDuplicateSchoolNumber_IsRejected()
    {
        var first = await _service.CreateReaderAsync(ValidReader("AB12"));
        var second = await _service.CreateReaderAsync(ValidReader("ab12"));

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);

        await using var verify = NewContext();
        Assert.Equal(1, await verify.Readers.CountAsync());
    }

    [Fact]
    public async Task UpdateBook_PersistsChanges()
    {
        var created = await _service.CreateBookAsync(ValidBook());

        var updated = await _service.UpdateBookAsync(
            created.Value,
            new BookInput("Ново заглавие", "Нов автор", null, null, 1900, "Описание"));

        Assert.True(updated.IsSuccess);

        await using var verify = NewContext();
        var book = await verify.Books.SingleAsync();

        Assert.Equal("Ново заглавие", book.Title);
        Assert.Equal("Нов автор", book.Author);
        Assert.Null(book.Isbn);
        Assert.Equal(1900, book.PublishedYear);
    }

    [Fact]
    public async Task UniqueIsbnIndex_RejectsDuplicateAtDatabaseLevel()
    {
        _db.Books.Add(new Book { Title = "Първа", Author = "Автор", Isbn = ValidIsbn });
        await _db.SaveChangesAsync();

        _db.Books.Add(new Book { Title = "Втора", Author = "Автор", Isbn = ValidIsbn });

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    [Fact]
    public async Task UpdateReader_DeactivatingReaderWithActiveLoan_IsRejected()
    {        var book = await _service.CreateBookAsync(ValidBook());
        var copy = await _service.AddCopyAsync(book.Value, "ИНВ-001");
        var reader = await _service.CreateReaderAsync(ValidReader());

        var copyEntity = await _db.BookCopies.FindAsync(copy.Value);
        Assert.NotNull(copyEntity);
        copyEntity!.MarkAsLoaned();

        _db.Loans.Add(new Loan
        {
            BookCopyId = copyEntity.Id,
            ReaderId = reader.Value,
            LoanDateUtc = DateTime.UtcNow.Date.AddDays(-2),
            DueDateUtc = DateTime.UtcNow.Date.AddDays(12),
            Status = LoanStatus.Active
        });
        await _db.SaveChangesAsync();

        var result = await _service.UpdateReaderAsync(
            reader.Value,
            ValidReader() with { IsActive = false });

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.IsActive));

        await using var verify = NewContext();
        Assert.True((await verify.Readers.SingleAsync()).IsActive);
    }

    [Fact]
    public async Task BorrowAndReturn_PersistsLoanAndCopyStatus()
    {
        var book = await _service.CreateBookAsync(ValidBook());
        var copy = await _service.AddCopyAsync(book.Value, "ИНВ-001");
        var reader = await _service.CreateReaderAsync(ValidReader());

        var borrow = await _service.BorrowAsync(reader.Value, copy.Value);

        Assert.True(borrow.IsSuccess);

        await using (var verify = NewContext())
        {
            var loan = await verify.Loans
                .Include(item => item.BookCopy)
                .SingleAsync();

            Assert.Equal(reader.Value, loan.ReaderId);
            Assert.Equal(copy.Value, loan.BookCopyId);
            Assert.Equal(LoanStatus.Active, loan.Status);
            Assert.Equal(BookCopyStatus.OnLoan, loan.BookCopy.Status);
            Assert.Equal(DateTime.UtcNow.Date, loan.LoanDateUtc.Date);
            Assert.Equal(
                DateTime.UtcNow.Date.AddDays(LoanPolicy.LoanPeriodDays),
                loan.DueDateUtc.Date);
        }

        var returnResult = await _service.ReturnAsync(borrow.Value);

        Assert.True(returnResult.IsSuccess);

        await using (var verify = NewContext())
        {
            var loan = await verify.Loans.SingleAsync();
            var returnedCopy = await verify.BookCopies.SingleAsync();

            Assert.Equal(LoanStatus.Returned, loan.Status);
            Assert.NotNull(loan.ReturnedAtUtc);
            Assert.Equal(BookCopyStatus.Available, returnedCopy.Status);
        }
    }

    [Fact]
    public async Task Borrow_WhenCopyIsAlreadyOnLoan_IsRejected()
    {
        var book = await _service.CreateBookAsync(ValidBook());
        var copy = await _service.AddCopyAsync(book.Value, "ИНВ-001");
        var firstReader = await _service.CreateReaderAsync(ValidReader("12345"));
        var secondReader = await _service.CreateReaderAsync(ValidReader("67890"));

        var first = await _service.BorrowAsync(firstReader.Value, copy.Value);
        var second = await _service.BorrowAsync(secondReader.Value, copy.Value);

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);

        await using var verify = NewContext();
        Assert.Equal(1, await verify.Loans.CountAsync());
        Assert.Equal(
            BookCopyStatus.OnLoan,
            (await verify.BookCopies.SingleAsync()).Status);
    }

    [Fact]
    public async Task Borrow_WhenReaderHasThreeActiveLoans_IsRejected()
    {
        var book = await _service.CreateBookAsync(ValidBook());
        var reader = await _service.CreateReaderAsync(ValidReader());

        for (var i = 0; i < LoanPolicy.MaxActiveLoansPerReader; i++)
        {
            var copy = await _service.AddCopyAsync(book.Value, $"ИНВ-00{i + 1}");
            var borrow = await _service.BorrowAsync(reader.Value, copy.Value);
            Assert.True(borrow.IsSuccess);
        }

        var fourthCopy = await _service.AddCopyAsync(book.Value, "ИНВ-004");
        var rejected = await _service.BorrowAsync(reader.Value, fourthCopy.Value);

        Assert.False(rejected.IsSuccess);
        Assert.Contains(rejected.Errors, error => error.Field == "ReaderId");

        await using var verify = NewContext();
        Assert.Equal(
            LoanPolicy.MaxActiveLoansPerReader,
            await verify.Loans.CountAsync(loan => loan.Status == LoanStatus.Active));
    }

    [Fact]
    public async Task UniqueActiveLoanIndex_RejectsSecondActiveLoanForSameCopy()
    {
        var book = await _service.CreateBookAsync(ValidBook());
        var copy = await _service.AddCopyAsync(book.Value, "ИНВ-001");
        var firstReader = await _service.CreateReaderAsync(ValidReader("12345"));
        var secondReader = await _service.CreateReaderAsync(ValidReader("67890"));

        var borrow = await _service.BorrowAsync(firstReader.Value, copy.Value);
        Assert.True(borrow.IsSuccess);

        _db.Loans.Add(new Loan
        {
            BookCopyId = copy.Value,
            ReaderId = secondReader.Value,
            LoanDateUtc = DateTime.UtcNow.Date,
            DueDateUtc = DateTime.UtcNow.Date.AddDays(LoanPolicy.LoanPeriodDays),
            Status = LoanStatus.Active
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    [Fact]
    public async Task Return_WhenLoanIsAlreadyReturned_IsRejected()
    {
        var book = await _service.CreateBookAsync(ValidBook());
        var copy = await _service.AddCopyAsync(book.Value, "ИНВ-001");
        var reader = await _service.CreateReaderAsync(ValidReader());
        var borrow = await _service.BorrowAsync(reader.Value, copy.Value);

        var first = await _service.ReturnAsync(borrow.Value);
        var second = await _service.ReturnAsync(borrow.Value);

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);

        await using var verify = NewContext();
        Assert.Equal(
            0,
            await verify.Loans.CountAsync(loan => loan.Status == LoanStatus.Active));
    }
}
