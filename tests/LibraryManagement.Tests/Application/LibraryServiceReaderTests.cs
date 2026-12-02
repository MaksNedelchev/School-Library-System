using LibraryManagement.Application.Models;
using LibraryManagement.Application.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Tests.Application;

public class LibraryServiceReaderTests
{
    private static LibraryService CreateService(FakeLibraryStore store) =>
        new(store, store, store, store);

    private static ReaderInput ValidReader(string schoolNumber = "12345") =>
        new(schoolNumber, "Иван", "Петров", "8А", ReaderType.Student, "ivan@example.com", true);

    private static async Task<Reader> SeedReaderAsync(
        FakeLibraryStore store,
        string schoolNumber = "12345")
    {
        var service = CreateService(store);
        var result = await service.CreateReaderAsync(ValidReader(schoolNumber));

        Assert.True(result.IsSuccess);
        return store.Readers.Single(reader => reader.Id == result.Value);
    }

    [Fact]
    public async Task CreateReader_WithValidData_PersistsReader()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var result = await service.CreateReaderAsync(
            new ReaderInput(" 12345 ", " Иван ", " Петров ", " 8А ", ReaderType.Student, " ivan@example.com ", true));

        Assert.True(result.IsSuccess);

        var reader = Assert.Single(store.Readers);
        Assert.Equal("12345", reader.SchoolNumber);
        Assert.Equal("Иван", reader.FirstName);
        Assert.Equal("Петров", reader.LastName);
        Assert.Equal("8А", reader.ClassName);
        Assert.True(reader.IsActive);
    }

    [Fact]
    public async Task CreateReader_WithDuplicateSchoolNumberIgnoringCase_ReturnsError()
    {
        var store = new FakeLibraryStore();
        await SeedReaderAsync(store, "AB12");
        var service = CreateService(store);

        var result = await service.CreateReaderAsync(ValidReader("ab12"));

        Assert.False(result.IsSuccess);
        Assert.Contains(
            result.Errors,
            error => error.Field == nameof(ReaderInput.SchoolNumber));
        Assert.Single(store.Readers);
    }

    [Fact]
    public async Task CreateReader_WithInvalidEmail_DoesNotPersistReader()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var result = await service.CreateReaderAsync(
            ValidReader() with { Email = "not-an-email" });

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.Email));
        Assert.Empty(store.Readers);
    }

    [Fact]
    public async Task UpdateReader_ChangesData()
    {
        var store = new FakeLibraryStore();
        var reader = await SeedReaderAsync(store);
        var service = CreateService(store);

        var result = await service.UpdateReaderAsync(
            reader.Id,
            new ReaderInput("54321", "Мария", "Иванова", "10Б", ReaderType.Teacher, null, true));

        Assert.True(result.IsSuccess);
        Assert.Equal("54321", reader.SchoolNumber);
        Assert.Equal("Мария", reader.FirstName);
        Assert.Equal("Иванова", reader.LastName);
        Assert.Equal("10Б", reader.ClassName);
        Assert.Equal(ReaderType.Teacher, reader.Type);
        Assert.Null(reader.Email);
    }

    [Fact]
    public async Task UpdateReader_KeepingOwnSchoolNumber_Succeeds()
    {
        var store = new FakeLibraryStore();
        var reader = await SeedReaderAsync(store);
        var service = CreateService(store);

        var result = await service.UpdateReaderAsync(reader.Id, ValidReader());

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateReader_WithSchoolNumberOfAnotherReader_ReturnsError()
    {
        var store = new FakeLibraryStore();
        await SeedReaderAsync(store, "AB12");
        var second = await SeedReaderAsync(store, "CD34");
        var service = CreateService(store);

        var result = await service.UpdateReaderAsync(second.Id, ValidReader("ab12"));

        Assert.False(result.IsSuccess);
        Assert.Contains(
            result.Errors,
            error => error.Field == nameof(ReaderInput.SchoolNumber));
    }

    [Fact]
    public async Task UpdateReader_DeactivatingReaderWithActiveLoan_ReturnsError()
    {
        var store = new FakeLibraryStore();
        var reader = await SeedReaderAsync(store);
        reader.Loans.Add(new Loan
        {
            Status = LoanStatus.Active,
            LoanDateUtc = DateTime.UtcNow.Date.AddDays(-2),
            DueDateUtc = DateTime.UtcNow.Date.AddDays(12)
        });
        var service = CreateService(store);

        var result = await service.UpdateReaderAsync(
            reader.Id,
            ValidReader() with { IsActive = false });

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.IsActive));
        Assert.True(reader.IsActive);
    }

    [Fact]
    public async Task UpdateReader_DeactivatingReaderWithoutLoans_Succeeds()
    {
        var store = new FakeLibraryStore();
        var reader = await SeedReaderAsync(store);
        var service = CreateService(store);

        var result = await service.UpdateReaderAsync(
            reader.Id,
            ValidReader() with { IsActive = false });

        Assert.True(result.IsSuccess);
        Assert.False(reader.IsActive);
    }

    [Fact]
    public async Task UpdateReader_WithUnknownId_ReturnsError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var result = await service.UpdateReaderAsync(99, ValidReader());

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Message.Contains("не е намерен"));
    }

    [Fact]
    public async Task GetReader_ReturnsActiveLoansWithBookData()
    {
        var store = new FakeLibraryStore();
        var book = new Book { Id = 1, Title = "Под игото", Author = "Иван Вазов" };
        store.Books.Add(book);

        var copy = new BookCopy
        {
            Id = 1,
            BookId = book.Id,
            Book = book,
            InventoryNumber = "ИНВ-001",
            Status = BookCopyStatus.OnLoan
        };
        store.Copies.Add(copy);

        var reader = await SeedReaderAsync(store);
        reader.Loans.Add(new Loan
        {
            Id = 1,
            BookCopyId = copy.Id,
            BookCopy = copy,
            ReaderId = reader.Id,
            Reader = reader,
            LoanDateUtc = DateTime.UtcNow.Date.AddDays(-20),
            DueDateUtc = DateTime.UtcNow.Date.AddDays(-6),
            Status = LoanStatus.Active
        });

        var service = CreateService(store);
        var details = await service.GetReaderAsync(reader.Id);

        Assert.NotNull(details);
        var loan = Assert.Single(details!.ActiveLoans);
        Assert.Equal("Под игото", loan.BookTitle);
        Assert.Equal("ИНВ-001", loan.InventoryNumber);
        Assert.True(loan.IsOverdue);
    }

    [Fact]
    public async Task GetReader_WithUnknownId_ReturnsNull()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        Assert.Null(await service.GetReaderAsync(42));
    }
}
