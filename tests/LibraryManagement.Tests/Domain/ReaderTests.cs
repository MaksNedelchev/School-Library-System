using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Domain.Policies;

namespace LibraryManagement.Tests.Domain;

public class ReaderTests
{
    private static Loan ActiveLoan() => new()
    {
        Status = LoanStatus.Active,
        LoanDateUtc = DateTime.UtcNow.Date,
        DueDateUtc = DateTime.UtcNow.Date.AddDays(14)
    };

    [Fact]
    public void CanBorrowMore_WhenNoLoans_ReturnsTrue()
    {
        var reader = new Reader();

        Assert.True(reader.CanBorrowMore());
    }

    [Fact]
    public void CanBorrowMore_WhenBelowLimit_ReturnsTrue()
    {
        var reader = new Reader();
        reader.Loans.Add(ActiveLoan());
        reader.Loans.Add(ActiveLoan());

        Assert.True(reader.CanBorrowMore());
    }

    [Fact]
    public void CanBorrowMore_WhenLimitReached_ReturnsFalse()
    {
        var reader = new Reader();
        for (var i = 0; i < LoanPolicy.MaxActiveLoansPerReader; i++)
        {
            reader.Loans.Add(ActiveLoan());
        }

        Assert.False(reader.CanBorrowMore());
    }

    [Fact]
    public void ActiveLoanCount_IgnoresReturnedLoans()
    {
        var reader = new Reader();
        reader.Loans.Add(ActiveLoan());
        reader.Loans.Add(new Loan
        {
            Status = LoanStatus.Returned,
            LoanDateUtc = DateTime.UtcNow.Date.AddDays(-20),
            DueDateUtc = DateTime.UtcNow.Date.AddDays(-6),
            ReturnedAtUtc = DateTime.UtcNow.Date.AddDays(-5)
        });

        Assert.Equal(1, reader.ActiveLoanCount);
    }

    [Fact]
    public void ChangeActiveStatus_WhenNoLoans_DeactivatesReader()
    {
        var reader = new Reader();

        reader.ChangeActiveStatus(false);

        Assert.False(reader.IsActive);
    }

    [Fact]
    public void ChangeActiveStatus_WhenActiveLoans_Throws()
    {
        var reader = new Reader();
        reader.Loans.Add(ActiveLoan());

        Assert.Throws<InvalidOperationException>(
            () => reader.ChangeActiveStatus(false));
    }

    [Fact]
    public void ChangeActiveStatus_CanReactivateReader()
    {
        var reader = new Reader { IsActive = false };

        reader.ChangeActiveStatus(true);

        Assert.True(reader.IsActive);
    }
}
