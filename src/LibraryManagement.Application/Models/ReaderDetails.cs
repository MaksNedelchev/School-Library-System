using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Models;

/// <summary>Пълни данни за читател заедно с активните му заемания.</summary>
public sealed record ReaderDetails(
    int Id,
    string SchoolNumber,
    string FirstName,
    string LastName,
    string? ClassName,
    ReaderType Type,
    string? Email,
    bool IsActive,
    DateTime RegisteredAtUtc,
    IReadOnlyList<ReaderLoanItem> ActiveLoans)
{
    public string FullName => $"{FirstName} {LastName}".Trim();

    public int OverdueLoanCount => ActiveLoans.Count(loan => loan.IsOverdue);

    public bool HasOverdueLoans => OverdueLoanCount > 0;
}
