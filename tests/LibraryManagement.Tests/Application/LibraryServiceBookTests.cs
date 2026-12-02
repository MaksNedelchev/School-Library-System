using LibraryManagement.Application.Models;
using LibraryManagement.Application.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Tests.Application;

public class LibraryServiceBookTests
{
    private const string ValidIsbn = "9780306406157";

    private static LibraryService CreateService(FakeLibraryStore store) =>
        new(store, store, store, store);

    private static BookInput ValidBook(
        string title = "Под игото",
        string? isbn = ValidIsbn) =>
        new(title, "Иван Вазов", "Класика", isbn, 1894, "Роман.");

    private static async Task<Book> SeedBookAsync(
        FakeLibraryStore store,
        string title = "Под игото",
        string? isbn = ValidIsbn)
    {
        var service = CreateService(store);
        var result = await service.CreateBookAsync(ValidBook(title, isbn));

        Assert.True(result.IsSuccess);
        return store.Books.Single(book => book.Id == result.Value);
    }

    [Fact]
    public async Task CreateBook_WithValidData_PersistsBook()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var result = await service.CreateBookAsync(ValidBook());

        Assert.True(result.IsSuccess);
        Assert.True(result.Value > 0);

        var book = Assert.Single(store.Books);
        Assert.Equal("Под игото", book.Title);
        Assert.Equal("Иван Вазов", book.Author);
        Assert.Equal(ValidIsbn, book.Isbn);
        Assert.Equal(1894, book.PublishedYear);
    }

    [Fact]
    public async Task CreateBook_WithInvalidData_DoesNotPersistBook()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var result = await service.CreateBookAsync(
            new BookInput("   ", "", null, null, null, null));

        Assert.False(result.IsSuccess);
        Assert.Empty(store.Books);
    }

    [Fact]
    public async Task CreateBook_WithDuplicateIsbn_ReturnsError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);
        await SeedBookAsync(store);

        var result = await service.CreateBookAsync(
            ValidBook(title: "Друга книга"));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == nameof(BookInput.Isbn));
        Assert.Single(store.Books);
    }

    [Fact]
    public async Task CreateBook_WithoutIsbn_AllowsMultipleTitles()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var first = await service.CreateBookAsync(ValidBook(isbn: null));
        var second = await service.CreateBookAsync(ValidBook(title: "Втора", isbn: null));

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(2, store.Books.Count);
    }

    [Fact]
    public async Task UpdateBook_WithValidData_ChangesValues()
    {
        var store = new FakeLibraryStore();
        var book = await SeedBookAsync(store);
        var service = CreateService(store);

        var result = await service.UpdateBookAsync(
            book.Id,
            new BookInput("Ново заглавие", "Нов автор", "Поезия", null, 1900, null));

        Assert.True(result.IsSuccess);
        Assert.Equal("Ново заглавие", book.Title);
        Assert.Equal("Нов автор", book.Author);
        Assert.Equal("Поезия", book.Category);
        Assert.Null(book.Isbn);
        Assert.Equal(1900, book.PublishedYear);
    }

    [Fact]
    public async Task UpdateBook_KeepingOwnIsbn_Succeeds()
    {
        var store = new FakeLibraryStore();
        var book = await SeedBookAsync(store);
        var service = CreateService(store);

        var result = await service.UpdateBookAsync(book.Id, ValidBook());

        Assert.True(result.IsSuccess);
        Assert.Equal(ValidIsbn, book.Isbn);
    }

    [Fact]
    public async Task UpdateBook_WithIsbnOfAnotherBook_ReturnsError()
    {
        var store = new FakeLibraryStore();
        await SeedBookAsync(store, "Първа", ValidIsbn);
        var second = await SeedBookAsync(store, "Втора", "0306406152");
        var service = CreateService(store);

        var result = await service.UpdateBookAsync(
            second.Id,
            ValidBook("Втора", ValidIsbn));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == nameof(BookInput.Isbn));
    }

    [Fact]
    public async Task UpdateBook_WithUnknownId_ReturnsError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var result = await service.UpdateBookAsync(1, ValidBook());

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Message.Contains("не е намерена"));
    }

    [Fact]
    public async Task AddCopy_WithValidNumber_AddsAvailableCopy()
    {
        var store = new FakeLibraryStore();
        var book = await SeedBookAsync(store);
        var service = CreateService(store);

        var result = await service.AddCopyAsync(book.Id, "  ИНВ-001 ");

        Assert.True(result.IsSuccess);

        var copy = Assert.Single(store.Copies);
        Assert.Equal("ИНВ-001", copy.InventoryNumber);
        Assert.Equal(BookCopyStatus.Available, copy.Status);
        Assert.Equal(book.Id, copy.BookId);
    }

    [Fact]
    public async Task AddCopy_WithDuplicateNumberIgnoringCase_ReturnsError()
    {
        var store = new FakeLibraryStore();
        var book = await SeedBookAsync(store);
        var service = CreateService(store);
        await service.AddCopyAsync(book.Id, "ИНВ-001");

        var result = await service.AddCopyAsync(book.Id, "инв-001");

        Assert.False(result.IsSuccess);
        Assert.Contains(
            result.Errors,
            error => error.Field == nameof(BookCopyInput.InventoryNumber));
        Assert.Single(store.Copies);
    }

    [Fact]
    public async Task AddCopy_ToUnknownBook_ReturnsError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var result = await service.AddCopyAsync(99, "ИНВ-001");

        Assert.False(result.IsSuccess);
        Assert.Empty(store.Copies);
    }

    [Fact]
    public async Task UpdateCopy_ChangesNumberAndStatus()
    {
        var store = new FakeLibraryStore();
        var book = await SeedBookAsync(store);
        var service = CreateService(store);
        var copyId = (await service.AddCopyAsync(book.Id, "ИНВ-001")).Value;

        var result = await service.UpdateCopyAsync(
            copyId,
            new BookCopyInput("ИНВ-002", BookCopyStatus.Lost));

        Assert.True(result.IsSuccess);

        var copy = Assert.Single(store.Copies);
        Assert.Equal("ИНВ-002", copy.InventoryNumber);
        Assert.Equal(BookCopyStatus.Lost, copy.Status);
    }

    [Fact]
    public async Task UpdateCopy_WithDuplicateNumber_ReturnsError()
    {
        var store = new FakeLibraryStore();
        var book = await SeedBookAsync(store);
        var service = CreateService(store);
        await service.AddCopyAsync(book.Id, "ИНВ-001");
        var secondId = (await service.AddCopyAsync(book.Id, "ИНВ-002")).Value;

        var result = await service.UpdateCopyAsync(
            secondId,
            new BookCopyInput("ИНВ-001", BookCopyStatus.Available));

        Assert.False(result.IsSuccess);
        Assert.Contains(
            result.Errors,
            error => error.Field == nameof(BookCopyInput.InventoryNumber));
    }

    [Fact]
    public async Task UpdateCopy_WhenOnLoan_ReturnsError()
    {
        var store = new FakeLibraryStore();
        var book = await SeedBookAsync(store);
        var service = CreateService(store);
        var copyId = (await service.AddCopyAsync(book.Id, "ИНВ-001")).Value;
        store.Copies.Single().MarkAsLoaned();

        var result = await service.UpdateCopyAsync(
            copyId,
            new BookCopyInput("ИНВ-001", BookCopyStatus.Available));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == nameof(BookCopyInput.Status));
    }

    [Fact]
    public async Task GetBook_ReturnsCopiesAndAvailability()
    {
        var store = new FakeLibraryStore();
        var book = await SeedBookAsync(store);
        var service = CreateService(store);
        await service.AddCopyAsync(book.Id, "ИНВ-001");
        await service.AddCopyAsync(book.Id, "ИНВ-002");
        store.Copies[1].MarkAsLoaned();

        var details = await service.GetBookAsync(book.Id);

        Assert.NotNull(details);
        Assert.Equal(2, details.TotalCopies);
        Assert.Equal(1, details.AvailableCopies);
        Assert.Equal(2, details.Copies.Count);
    }

    [Fact]
    public async Task GetBook_WithUnknownId_ReturnsNull()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        Assert.Null(await service.GetBookAsync(42));
    }
}
