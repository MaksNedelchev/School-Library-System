using LibraryManagement.Application.Models;
using LibraryManagement.Application.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Tests.Application;

public class LibraryServiceSearchOverdueTests
{
    private static LibraryService CreateService(FakeLibraryStore store) =>
        new(store, store, store, store);

    private static async Task<Book> AddBookAsync(
        FakeLibraryStore store,
        string title,
        string author,
        string? category = null)
    {
        var service = CreateService(store);
        var result = await service.CreateBookAsync(
            new BookInput(title, author, category, null, null, null));

        Assert.True(result.IsSuccess);
        return store.Books.Single(book => book.Id == result.Value);
    }

    private static async Task<(Reader Reader, Book Book)> SeedLendingAsync(
        FakeLibraryStore store,
        string schoolNumber = "12345",
        string firstName = "Иван",
        string lastName = "Петров",
        string title = "Под игото",
        string author = "Иван Вазов")
    {
        var book = await AddBookAsync(store, title, author, "Класика");
        var readerResult = await CreateService(store).CreateReaderAsync(
            new ReaderInput(
                schoolNumber,
                firstName,
                lastName,
                "8А",
                ReaderType.Student,
                null,
                true));

        Assert.True(readerResult.IsSuccess);

        return (
            store.Readers.Single(reader => reader.Id == readerResult.Value),
            book);
    }

    private static async Task<(int CopyId, int LoanId)> BorrowAsync(
        LibraryService service,
        FakeLibraryStore store,
        int readerId,
        int bookId,
        string inventoryNumber)
    {
        var copy = await service.AddCopyAsync(bookId, inventoryNumber);
        Assert.True(copy.IsSuccess);

        var loan = await service.BorrowAsync(readerId, copy.Value);
        Assert.True(loan.IsSuccess);

        return (copy.Value, loan.Value);
    }

    [Fact]
    public async Task Search_ByTitle_ReturnsMatchingBook()
    {
        var store = new FakeLibraryStore();
        await AddBookAsync(store, "Под игото", "Иван Вазов");
        await AddBookAsync(store, "1984", "Джордж Оруел");
        await AddBookAsync(store, "Малкият принц", "Антоан дьо Сент-Екзюпери");
        var service = CreateService(store);

        var results = await service.SearchBooksAsync("игото");

        var book = Assert.Single(results);
        Assert.Equal("Под игото", book.Title);
    }

    [Fact]
    public async Task Search_ByAuthor_IsCaseInsensitiveAndReturnsAllTitles()
    {
        var store = new FakeLibraryStore();
        await AddBookAsync(store, "Под игото", "Иван Вазов");
        await AddBookAsync(store, "Нова земя", "Иван Вазов");
        await AddBookAsync(store, "1984", "Джордж Оруел");
        var service = CreateService(store);

        var results = await service.SearchBooksAsync("  ВАЗОВ ");

        Assert.Equal(2, results.Count);
        Assert.All(results, book => Assert.Equal("Иван Вазов", book.Author));
    }

    [Fact]
    public async Task Search_WithMultipleWords_MatchesAcrossTitleAndAuthor()
    {
        var store = new FakeLibraryStore();
        await AddBookAsync(store, "Под игото", "Иван Вазов");
        await AddBookAsync(store, "1984", "Джордж Оруел");
        var service = CreateService(store);

        var results = await service.SearchBooksAsync("под   вазов");

        var book = Assert.Single(results);
        Assert.Equal("Под игото", book.Title);
    }

    [Fact]
    public async Task Search_WithUnknownTerm_ReturnsEmpty()
    {
        var store = new FakeLibraryStore();
        await AddBookAsync(store, "Под игото", "Иван Вазов");
        var service = CreateService(store);

        var results = await service.SearchBooksAsync("няма такава книга");

        Assert.Empty(results);
    }

    [Fact]
    public async Task Search_WithEmptyTerm_ReturnsFullCatalogWithAvailability()
    {
        var store = new FakeLibraryStore();
        var (reader, first) = await SeedLendingAsync(store);
        var second = await AddBookAsync(store, "1984", "Джордж Оруел");
        var service = CreateService(store);

        await BorrowAsync(service, store, reader.Id, first.Id, "ИНВ-001");
        var secondCopy = await service.AddCopyAsync(second.Id, "ИНВ-002");
        Assert.True(secondCopy.IsSuccess);

        var results = await service.SearchBooksAsync(null);

        Assert.Equal(2, results.Count);
        var borrowed = Assert.Single(results, item => item.Id == first.Id);
        Assert.Equal(1, borrowed.TotalCopies);
        Assert.Equal(0, borrowed.AvailableCopies);
        var other = Assert.Single(results, item => item.Id == second.Id);
        Assert.Equal(1, other.AvailableCopies);
    }

    [Fact]
    public async Task Search_OnlyAvailable_ExcludesTitlesWithoutFreeCopies()
    {
        var store = new FakeLibraryStore();
        var available = await SeedLendingAsync(store);
        var unavailable = await AddBookAsync(store, "1984", "Джордж Оруел");
        var noCopies = await AddBookAsync(store, "Без копия", "Неизвестен автор");
        var service = CreateService(store);

        var copyResult = await service.AddCopyAsync(available.Book.Id, "ИНВ-001");
        Assert.True(copyResult.IsSuccess);
        store.Copies.Single(copy => copy.Id == copyResult.Value).MarkAsLoaned();

        var secondCopy = await service.AddCopyAsync(available.Book.Id, "ИНВ-002");
        Assert.True(secondCopy.IsSuccess);

        var unavailableCopy = await service.AddCopyAsync(unavailable.Id, "ИНВ-003");
        Assert.True(unavailableCopy.IsSuccess);
        store.Copies.Single(copy => copy.Id == unavailableCopy.Value).MarkAsLoaned();

        var results = await service.SearchBooksAsync(null, onlyAvailable: true);

        var book = Assert.Single(results);
        Assert.Equal(available.Book.Id, book.Id);
        Assert.Equal(2, book.TotalCopies);
        Assert.Equal(1, book.AvailableCopies);
        Assert.DoesNotContain(results, item => item.Id == unavailable.Id);
        Assert.DoesNotContain(results, item => item.Id == noCopies.Id);
    }

    [Fact]
    public async Task GetActiveLoans_OnlyOverdue_ReturnsOverdueLoans()
    {
        var store = new FakeLibraryStore();
        var (firstReader, firstBook) = await SeedLendingAsync(store, "12345");
        var (secondReader, secondBook) = await SeedLendingAsync(
            store,
            "67890",
            "Мария",
            "Иванова",
            "1984",
            "Джордж Оруел");
        var service = CreateService(store);

        var (_, overdueLoanId) = await BorrowAsync(
            service, store, firstReader.Id, firstBook.Id, "ИНВ-001");
        await BorrowAsync(service, store, secondReader.Id, secondBook.Id, "ИНВ-002");

        store.Loans.Single(loan => loan.Id == overdueLoanId).DueDateUtc =
            DateTime.UtcNow.Date.AddDays(-3);

        var overdue = await service.GetActiveLoansAsync(onlyOverdue: true);

        var loan = Assert.Single(overdue);
        Assert.Equal(overdueLoanId, loan.Id);
        Assert.True(loan.IsOverdue);
        Assert.Equal(3, loan.DaysOverdue);
    }

    [Fact]
    public async Task GetActiveLoans_BySearch_FiltersByBookOrReader()
    {
        var store = new FakeLibraryStore();
        var (firstReader, firstBook) = await SeedLendingAsync(store, "12345");
        var (secondReader, secondBook) = await SeedLendingAsync(
            store,
            "67890",
            "Мария",
            "Иванова",
            "1984",
            "Джордж Оруел");
        var service = CreateService(store);
        await BorrowAsync(service, store, firstReader.Id, firstBook.Id, "ИНВ-001");
        await BorrowAsync(service, store, secondReader.Id, secondBook.Id, "ИНВ-002");

        var byTitle = await service.GetActiveLoansAsync("1984");
        var byReader = await service.GetActiveLoansAsync("иванова");
        var byInventory = await service.GetActiveLoansAsync("ИНВ-001");
        var noMatch = await service.GetActiveLoansAsync("няма");

        Assert.Equal("1984", Assert.Single(byTitle).BookTitle);
        Assert.Equal("Мария Иванова", Assert.Single(byReader).ReaderName);
        Assert.Equal("Под игото", Assert.Single(byInventory).BookTitle);
        Assert.Empty(noMatch);
    }

    [Fact]
    public async Task Borrow_WhenReaderHasOverdueLoan_IsRejected()
    {
        var store = new FakeLibraryStore();
        var (reader, book) = await SeedLendingAsync(store);
        var service = CreateService(store);

        var (_, loanId) = await BorrowAsync(
            service, store, reader.Id, book.Id, "ИНВ-001");
        store.Loans.Single(loan => loan.Id == loanId).DueDateUtc =
            DateTime.UtcNow.Date.AddDays(-1);

        var nextCopy = await service.AddCopyAsync(book.Id, "ИНВ-002");
        var result = await service.BorrowAsync(reader.Id, nextCopy.Value);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == "ReaderId" &&
            error.Message.Contains("просрочено"));
        Assert.Single(store.Loans);
        Assert.Equal(
            BookCopyStatus.Available,
            store.Copies.Single(copy => copy.Id == nextCopy.Value).Status);
    }

    [Fact]
    public async Task Borrow_AfterReturningOverdueLoan_IsAllowed()
    {
        var store = new FakeLibraryStore();
        var (reader, book) = await SeedLendingAsync(store);
        var service = CreateService(store);

        var (_, loanId) = await BorrowAsync(
            service, store, reader.Id, book.Id, "ИНВ-001");
        store.Loans.Single(loan => loan.Id == loanId).DueDateUtc =
            DateTime.UtcNow.Date.AddDays(-1);

        var returnResult = await service.ReturnAsync(loanId);
        Assert.True(returnResult.IsSuccess);

        var nextCopy = await service.AddCopyAsync(book.Id, "ИНВ-002");
        var result = await service.BorrowAsync(reader.Id, nextCopy.Value);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, store.Loans.Count);
        Assert.Contains(store.Loans, loan => loan.Status == LoanStatus.Returned);
    }

    [Fact]
    public async Task Borrow_WhenLoanDueToday_IsAllowed()
    {
        var store = new FakeLibraryStore();
        var (reader, book) = await SeedLendingAsync(store);
        var service = CreateService(store);

        var (_, loanId) = await BorrowAsync(
            service, store, reader.Id, book.Id, "ИНВ-001");
        store.Loans.Single(loan => loan.Id == loanId).DueDateUtc =
            DateTime.UtcNow.Date;

        var nextCopy = await service.AddCopyAsync(book.Id, "ИНВ-002");
        var result = await service.BorrowAsync(reader.Id, nextCopy.Value);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Borrow_WhenSaveConflicts_ReturnsFriendlyError()
    {
        var store = new FakeLibraryStore();
        var (reader, book) = await SeedLendingAsync(store);
        var service = CreateService(store);
        var copy = await service.AddCopyAsync(book.Id, "ИНВ-001");
        store.ThrowConflictOnSave = true;

        var result = await service.BorrowAsync(reader.Id, copy.Value);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error =>
            error.Field == "BookCopyId" &&
            error.Message.Contains("току-що"));
    }

    [Fact]
    public async Task GetReadersAndDetails_ShowOverdueLoanCount()
    {
        var store = new FakeLibraryStore();
        var (reader, book) = await SeedLendingAsync(store);
        var service = CreateService(store);

        var (_, loanId) = await BorrowAsync(
            service, store, reader.Id, book.Id, "ИНВ-001");
        store.Loans.Single(loan => loan.Id == loanId).DueDateUtc =
            DateTime.UtcNow.Date.AddDays(-2);

        var readers = await service.GetReadersAsync();
        var item = Assert.Single(readers);
        Assert.Equal(1, item.ActiveLoanCount);
        Assert.Equal(1, item.OverdueLoanCount);

        var details = await service.GetReaderAsync(reader.Id);
        Assert.NotNull(details);
        Assert.True(details.HasOverdueLoans);
        Assert.Equal(1, details.OverdueLoanCount);
        Assert.True(Assert.Single(details.ActiveLoans).IsOverdue);
    }
}
