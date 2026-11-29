using LibraryManagement.Domain.Policies;

namespace LibraryManagement.Tests.Domain;

public class LoanPolicyTests
{
    [Fact]
    public void CalculateDueDate_AddsLoanPeriod()
    {
        var loanDate = new DateTime(2026, 11, 1, 15, 30, 0);

        var dueDate = LoanPolicy.CalculateDueDate(loanDate);

        Assert.Equal(new DateTime(2026, 11, 15), dueDate);
    }

    [Fact]
    public void MaxActiveLoansPerReader_IsThree()
    {
        Assert.Equal(3, LoanPolicy.MaxActiveLoansPerReader);
    }
}
