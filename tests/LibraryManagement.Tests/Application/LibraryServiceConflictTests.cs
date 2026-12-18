using LibraryManagement.Application.Models;
using LibraryManagement.Application.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Tests.Application;

/// <summary>
/// Компонентни тестове за обработката на конфликти при запис (уникални индекси)
/// в операциите за книги, копия и читатели. До Спринт 8 само заемането хващаше
/// <c>PersistenceConflictException</c>; останалите операции връщаха необработено изключение.
/// </summary>
public class LibraryServiceConflictTests
{
    private const string ValidIsbn = "9780306406157";

    private static LibraryService CreateService(FakeLibraryStore store) =>
        new(store, store, store, store);

    private static BookInput ValidBook(string? isbn = ValidIsbn) =>
        new("Под игото", "Иван Вазов", "Класика", isbn, 1894, null);

    private static ReaderInput ValidReader(string schoolNumber = "12345") =>
        new(schoolNumber, "Иван", "Петров", "8А", ReaderType.Student, null, true);

    [Fact]
    public async Task CreateBook_WhenSaveConflicts_ReturnsFriendlyIsbnError()
    {
        var store = new FakeLibraryStore { ThrowConflictOnSave = true };
        var service = CreateService(store);

        var result = await service.CreateBookAsync(ValidBook());

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == nameof(BookInput.Isbn) &&
            error.Message.Contains("ISBN"));
    }

    [Fact]
    public async Task UpdateBook_WhenSaveConflicts_ReturnsFriendlyIsbnError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);
        var book = await service.CreateBookAsync(ValidBook());
        Assert.True(book.IsSuccess);
        store.ThrowConflictOnSave = true;

        var result = await service.UpdateBookAsync(
            book.Value,
            ValidBook("0306406152"));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == nameof(BookInput.Isbn) &&
            error.Message.Contains("ISBN"));
    }

    [Fact]
    public async Task AddCopy_WhenSaveConflicts_ReturnsFriendlyInventoryNumberError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);
        var book = await service.CreateBookAsync(ValidBook());
        Assert.True(book.IsSuccess);
        store.ThrowConflictOnSave = true;

        var result = await service.AddCopyAsync(book.Value, "ИНВ-001");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == nameof(BookCopyInput.InventoryNumber) &&
            error.Message.Contains("Инвентарният номер"));
    }

    [Fact]
    public async Task UpdateCopy_WhenSaveConflicts_ReturnsFriendlyInventoryNumberError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);
        var book = await service.CreateBookAsync(ValidBook());
        var copy = await service.AddCopyAsync(book.Value, "ИНВ-001");
        Assert.True(copy.IsSuccess);
        store.ThrowConflictOnSave = true;

        var result = await service.UpdateCopyAsync(
            copy.Value,
            new BookCopyInput("ИНВ-002", BookCopyStatus.Available));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == nameof(BookCopyInput.InventoryNumber) &&
            error.Message.Contains("Инвентарният номер"));
    }

    [Fact]
    public async Task CreateReader_WhenSaveConflicts_ReturnsFriendlySchoolNumberError()
    {
        var store = new FakeLibraryStore { ThrowConflictOnSave = true };
        var service = CreateService(store);

        var result = await service.CreateReaderAsync(ValidReader());

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == nameof(ReaderInput.SchoolNumber) &&
            error.Message.Contains("Училищен номер"));
    }

    [Fact]
    public async Task UpdateReader_WhenSaveConflicts_ReturnsFriendlySchoolNumberError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);
        var reader = await service.CreateReaderAsync(ValidReader());
        Assert.True(reader.IsSuccess);
        store.ThrowConflictOnSave = true;

        var result = await service.UpdateReaderAsync(
            reader.Value,
            ValidReader("54321"));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == nameof(ReaderInput.SchoolNumber) &&
            error.Message.Contains("Училищен номер"));
    }

    [Fact]
    public async Task Return_WhenSaveConflicts_ReturnsFriendlyError()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);
        var book = await service.CreateBookAsync(ValidBook());
        var copy = await service.AddCopyAsync(book.Value, "ИНВ-001");
        var reader = await service.CreateReaderAsync(ValidReader());
        var loan = await service.BorrowAsync(reader.Value, copy.Value);
        Assert.True(loan.IsSuccess);
        store.ThrowConflictOnSave = true;

        var result = await service.ReturnAsync(loan.Value);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Message.Contains("вече е върнато"));
    }
}
