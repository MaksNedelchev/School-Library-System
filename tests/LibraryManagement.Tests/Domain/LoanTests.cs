using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Domain.Policies;

namespace LibraryManagement.Tests.Domain;

public class LoanTests
{
    private static Loan CreateLoan(DateTime loanDate) => new()
    {
        Id = 1,
        LoanDateUtc = loanDate.Date,
        DueDateUtc = loanDate.Date.AddDays(14),
        Status = LoanStatus.Active
    };

    [Fact]
    public void Create_SetsActiveStatusAndDueDate()
    {
        var loanDate = new DateTime(2026, 11, 1, 10, 30, 0);

        var loan = Loan.Create(readerId: 5, bookCopyId: 7, loanDate);

        Assert.Equal(5, loan.ReaderId);
        Assert.Equal(7, loan.BookCopyId);
        Assert.Equal(loanDate, loan.LoanDateUtc);
        Assert.Equal(loanDate.Date.AddDays(LoanPolicy.LoanPeriodDays), loan.DueDateUtc);
        Assert.Equal(LoanStatus.Active, loan.Status);
        Assert.True(loan.IsActive);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 2)]
    public void Create_WithInvalidIds_Throws(int readerId, int bookCopyId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Loan.Create(readerId, bookCopyId, DateTime.UtcNow));
    }

    [Fact]
    public void NewLoan_IsActiveAndNotOverdue()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);

        Assert.True(loan.IsActive);
        Assert.False(loan.IsOverdue(loanDate.AddDays(7)));
        Assert.Equal(0, loan.DaysOverdue(loanDate.AddDays(7)));
    }

    [Fact]
    public void IsOverdue_ReturnsTrueAfterDueDate()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);

        Assert.True(loan.IsOverdue(loanDate.AddDays(15)));
        Assert.Equal(1, loan.DaysOverdue(loanDate.AddDays(15)));
    }

    [Fact]
    public void IsOverdue_ReturnsFalseOnDueDate()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);

        Assert.False(loan.IsOverdue(loanDate.AddDays(14)));
    }

    [Fact]
    public void IsOverdue_AtEndOfDueDate_ReturnsFalse()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);
        var lastMomentOfDueDate = new DateTime(2026, 11, 15, 23, 59, 59);

        Assert.False(loan.IsOverdue(lastMomentOfDueDate));
        Assert.Equal(0, loan.DaysOverdue(lastMomentOfDueDate));
    }

    [Fact]
    public void IsOverdue_OneDayAfterDueDate_ReturnsTrue()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);
        var dayAfterDueDate = new DateTime(2026, 11, 16, 0, 0, 1);

        Assert.True(loan.IsOverdue(dayAfterDueDate));
        Assert.Equal(1, loan.DaysOverdue(dayAfterDueDate));
    }

    [Fact]
    public void DaysOverdue_CountsWholeCalendarDays()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);

        Assert.Equal(5, loan.DaysOverdue(new DateTime(2026, 11, 20, 18, 30, 0)));
    }

    [Fact]
    public void IsOverdue_ReturnedLoan_IsNeverOverdue()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);
        loan.MarkReturned(loanDate.AddDays(20));

        Assert.False(loan.IsOverdue(loanDate.AddDays(30)));
        Assert.Equal(0, loan.DaysOverdue(loanDate.AddDays(30)));
    }

    [Fact]
    public void MarkReturned_SetsReturnDateAndStatus()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);
        var returnedAt = loanDate.AddDays(5);

        loan.MarkReturned(returnedAt);

        Assert.Equal(LoanStatus.Returned, loan.Status);
        Assert.Equal(returnedAt, loan.ReturnedAtUtc);
        Assert.False(loan.IsActive);
    }

    [Fact]
    public void MarkReturned_WhenAlreadyReturned_Throws()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);
        loan.MarkReturned(loanDate.AddDays(5));

        Assert.Throws<InvalidOperationException>(
            () => loan.MarkReturned(loanDate.AddDays(6)));
    }

    [Fact]
    public void MarkReturned_WithDateBeforeLoanDate_Throws()
    {
        var loanDate = new DateTime(2026, 11, 1);
        var loan = CreateLoan(loanDate);

        Assert.Throws<ArgumentException>(
            () => loan.MarkReturned(loanDate.AddDays(-1)));
    }
}
