using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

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
