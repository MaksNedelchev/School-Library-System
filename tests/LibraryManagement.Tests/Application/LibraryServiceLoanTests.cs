using LibraryManagement.Application.Models;
using LibraryManagement.Application.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Domain.Policies;

namespace LibraryManagement.Tests.Application;

public class LibraryServiceLoanTests
{
    private static LibraryService CreateService(FakeLibraryStore store) =>
        new(store, store, store, store);

    private static async Task<(Reader Reader, BookCopy Copy)> SeedAsync(
        FakeLibraryStore store,
        string schoolNumber = "12345",
        string inventoryNumber = "ИНВ-001")
    {
        var service = CreateService(store);

        var book = await service.CreateBookAsync(
            new BookInput("Под игото", "Иван Вазов", null, null, 1894, null));
        var copy = await service.AddCopyAsync(book.Value, inventoryNumber);
        var reader = await service.CreateReaderAsync(
            new ReaderInput(schoolNumber, "Иван", "Петров", "8А", ReaderType.Student, null, true));

        return (
            store.Readers.Single(item => item.Id == reader.Value),
            store.Copies.Single(item => item.Id == copy.Value));
    }

    [Fact]
    public async Task Borrow_WithAvailableCopyAndActiveReader_MarksCopyAsLoaned()
    {
        var store = new FakeLibraryStore();
        var (reader, copy) = await SeedAsync(store);
        var service = CreateService(store);

        var result = await service.BorrowAsync(reader.Id, copy.Id);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value > 0);
        Assert.Equal(BookCopyStatus.OnLoan, copy.Status);
        Assert.Equal(1, reader.ActiveLoanCount);

        var loan = Assert.Single(store.Loans);
        Assert.Equal(reader.Id, loan.ReaderId);
        Assert.Equal(copy.Id, loan.BookCopyId);
        Assert.Equal(LoanStatus.Active, loan.Status);
        Assert.Equal(DateTime.UtcNow.Date, loan.LoanDateUtc.Date);
        Assert.Equal(
            DateTime.UtcNow.Date.AddDays(LoanPolicy.LoanPeriodDays),
            loan.DueDateUtc.Date);
    }

    [Fact]
    public async Task Borrow_SameCopyTwice_IsRejected()
    {
        var store = new FakeLibraryStore();
        var (firstReader, copy) = await SeedAsync(store);
        var secondReader = new Reader { SchoolNumber = "67890", IsActive = true };
        store.Add(secondReader);

        var service = CreateService(store);
        var first = await service.BorrowAsync(firstReader.Id, copy.Id);
        var second = await service.BorrowAsync(secondReader.Id, copy.Id);

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);
        Assert.Contains(
            second.Errors,
            error => error.Field == "BookCopyId");
        Assert.Single(store.Loans);
        Assert.Equal(BookCopyStatus.OnLoan, copy.Status);
    }

    [Fact]
    public async Task Borrow_WithInactiveReader_IsRejected()
    {
        var store = new FakeLibraryStore();
        var (reader, copy) = await SeedAsync(store);
        reader.IsActive = false;
        var service = CreateService(store);

        var result = await service.BorrowAsync(reader.Id, copy.Id);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == "ReaderId");
        Assert.Empty(store.Loans);
        Assert.Equal(BookCopyStatus.Available, copy.Status);
    }

    [Fact]
    public async Task Borrow_WithUnavailableCopy_IsRejected()
    {
        var store = new FakeLibraryStore();
        var (reader, copy) = await SeedAsync(store);
        copy.ChangeStatus(BookCopyStatus.Lost);
        var service = CreateService(store);

        var result = await service.BorrowAsync(reader.Id, copy.Id);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == "BookCopyId");
        Assert.Empty(store.Loans);
    }

    [Fact]
    public async Task Borrow_WhenReaderHasReachedLimit_IsRejected()
    {
        var store = new FakeLibraryStore();
        var (reader, copy) = await SeedAsync(store);
        var service = CreateService(store);

        for (var i = 0; i < LoanPolicy.MaxActiveLoansPerReader; i++)
        {
            reader.Loans.Add(new Loan
            {
                LoanDateUtc = DateTime.UtcNow.Date,
                DueDateUtc = DateTime.UtcNow.Date.AddDays(LoanPolicy.LoanPeriodDays),
                Status = LoanStatus.Active
            });
        }

        var result = await service.BorrowAsync(reader.Id, copy.Id);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == "ReaderId");
        Assert.Contains(
            result.Errors,
            error => error.Message.Contains(LoanPolicy.MaxActiveLoansPerReader.ToString()));
        Assert.Empty(store.Loans);
    }

    [Fact]
    public async Task Borrow_WithUnknownReader_IsRejected()
    {
        var store = new FakeLibraryStore();
        var (_, copy) = await SeedAsync(store);
        var service = CreateService(store);

        var result = await service.BorrowAsync(99, copy.Id);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == "ReaderId");
    }

    [Fact]
    public async Task Borrow_WithUnknownCopy_IsRejected()
    {
        var store = new FakeLibraryStore();
        var (reader, _) = await SeedAsync(store);
        var service = CreateService(store);

        var result = await service.BorrowAsync(reader.Id, 42);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Field == "BookCopyId");
    }

    [Fact]
    public async Task Return_ActiveLoan_ClosesLoanAndFreesCopy()
    {
        var store = new FakeLibraryStore();
        var (reader, copy) = await SeedAsync(store);
        var service = CreateService(store);
        var borrow = await service.BorrowAsync(reader.Id, copy.Id);

        var result = await service.ReturnAsync(borrow.Value);

        Assert.True(result.IsSuccess);

        var loan = Assert.Single(store.Loans);
        Assert.Equal(LoanStatus.Returned, loan.Status);
        Assert.NotNull(loan.ReturnedAtUtc);
        Assert.Equal(BookCopyStatus.Available, copy.Status);
        Assert.Equal(0, reader.ActiveLoanCount);
    }

    [Fact]
    public async Task Return_AlreadyReturnedLoan_IsRejected()
    {
        var store = new FakeLibraryStore();
        var (reader, copy) = await SeedAsync(store);
        var service = CreateService(store);
        var borrow = await service.BorrowAsync(reader.Id, copy.Id);
        await service.ReturnAsync(borrow.Value);

        var second = await service.ReturnAsync(borrow.Value);

        Assert.False(second.IsSuccess);
        Assert.Contains(second.Errors, error => error.Message.Contains("вече е приключено"));
    }

    [Fact]
    public async Task Return_WithUnknownLoan_IsRejected()
    {
        var store = new FakeLibraryStore();
        var service = CreateService(store);

        var result = await service.ReturnAsync(99);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Message.Contains("не е намерено"));
    }

    [Fact]
    public async Task GetActiveLoans_AfterBorrow_ContainsReaderAndBookData()
    {
        var store = new FakeLibraryStore();
        var (reader, copy) = await SeedAsync(store);
        var service = CreateService(store);
        await service.BorrowAsync(reader.Id, copy.Id);

        var loans = await service.GetActiveLoansAsync();

        var loan = Assert.Single(loans);
        Assert.Equal("Под игото", loan.BookTitle);
        Assert.Equal("ИНВ-001", loan.InventoryNumber);
        Assert.Equal(reader.FullName, loan.ReaderName);
        Assert.Equal("12345", loan.ReaderSchoolNumber);
        Assert.False(loan.IsOverdue);
    }

    [Fact]
    public async Task GetAvailableCopies_ReflectsLoanAndReturn()
    {
        var store = new FakeLibraryStore();
        var (reader, copy) = await SeedAsync(store);
        var service = CreateService(store);

        Assert.Single(await service.GetAvailableCopiesAsync());

        var borrow = await service.BorrowAsync(reader.Id, copy.Id);
        Assert.Empty(await service.GetAvailableCopiesAsync());

        await service.ReturnAsync(borrow.Value);
        Assert.Single(await service.GetAvailableCopiesAsync());
    }
}
