using System.ComponentModel.DataAnnotations.Schema;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Domain.Policies;

namespace LibraryManagement.Domain.Entities;

/// <summary>
/// Читател в библиотеката – ученик или учител.
/// Училищният номер е уникален идентификатор (BR-22).
/// </summary>
public class Reader
{
    public int Id { get; set; }

    /// <summary>Училищен номер / уникален идентификатор на читателя.</summary>
    public string SchoolNumber { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    /// <summary>Клас, например „8А“. За учители може да е null.</summary>
    public string? ClassName { get; set; }

    public ReaderType Type { get; set; } = ReaderType.Student;

    public string? Email { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Всички заемания на читателя – активни и приключени.</summary>
    public ICollection<Loan> Loans { get; set; } = new List<Loan>();

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();

    [NotMapped]
    public int ActiveLoanCount =>
        Loans.Count(loan => loan.Status == LoanStatus.Active);

    /// <summary>Проверява дали читателят може да заеме още една книга (BR-03).</summary>
    public bool CanBorrowMore() =>
        ActiveLoanCount < LoanPolicy.MaxActiveLoansPerReader;

    /// <summary>
    /// Има ли читателят активно заемане с изтекъл срок към дадена дата.
    /// Читател с просрочие не може да заема нова книга (BR-23).
    /// </summary>
    public bool HasOverdueLoans(DateTime asOfUtc) =>
        Loans.Any(loan => loan.IsOverdue(asOfUtc));

    /// <summary>Брой активни просрочени заемания към дадена дата.</summary>
    public int CountOverdueLoans(DateTime asOfUtc) =>
        Loans.Count(loan => loan.IsOverdue(asOfUtc));

    /// <summary>
    /// Активира или деактивира читател. Читател с активни заемания
    /// не може да бъде деактивиран, докато не върне книгите си.
    /// </summary>
    public void ChangeActiveStatus(bool isActive)
    {
        if (!isActive && ActiveLoanCount > 0)
        {
            throw new InvalidOperationException(
                "Читател с активни заемания не може да бъде деактивиран.");
        }

        IsActive = isActive;
    }
}
