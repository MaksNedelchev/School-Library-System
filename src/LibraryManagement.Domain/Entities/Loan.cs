using System.ComponentModel.DataAnnotations.Schema;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Domain.Policies;

namespace LibraryManagement.Domain.Entities;

/// <summary>
/// Заемане на конкретно копие от конкретен читател.
/// Пази се като отделен запис, за да има пълна история и проследимост.
/// </summary>
public class Loan
{
    public int Id { get; set; }

    public int BookCopyId { get; set; }

    public BookCopy BookCopy { get; set; } = null!;

    public int ReaderId { get; set; }

    public Reader Reader { get; set; } = null!;

    /// <summary>Дата на заемане (в UTC, без значение за часа).</summary>
    public DateTime LoanDateUtc { get; set; }

    /// <summary>Краен срок за връщане (BR-04).</summary>
    public DateTime DueDateUtc { get; set; }

    /// <summary>Действителна дата на връщане; null, докато заемането е активно.</summary>
    public DateTime? ReturnedAtUtc { get; set; }

    public LoanStatus Status { get; set; } = LoanStatus.Active;

    [NotMapped]
    public bool IsActive => Status == LoanStatus.Active;

    /// <summary>
    /// Създава активно заемане с автоматично изчислен краен срок (BR-04).
    /// Проверките за наличност и право на заемане са в <c>LibraryService</c>,
    /// защото изискват заредени читател и копие.
    /// </summary>
    public static Loan Create(int readerId, int bookCopyId, DateTime loanDateUtc)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(readerId, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(bookCopyId, 1);

        return new Loan
        {
            ReaderId = readerId,
            BookCopyId = bookCopyId,
            LoanDateUtc = loanDateUtc,
            DueDateUtc = LoanPolicy.CalculateDueDate(loanDateUtc),
            Status = LoanStatus.Active
        };
    }

    /// <summary>
    /// Заемането е просрочено, ако е активно и текущата дата е след крайния срок (BR-13).
    /// </summary>
    public bool IsOverdue(DateTime asOfUtc) =>
        IsActive && asOfUtc.Date > DueDateUtc.Date;

    /// <summary>Брой дни закъснение; 0, ако заемането не е просрочено.</summary>
    public int DaysOverdue(DateTime asOfUtc) =>
        IsOverdue(asOfUtc) ? (asOfUtc.Date - DueDateUtc.Date).Days : 0;

    /// <summary>
    /// Приключва заемането с връщане. Повторно приключване е забранено (BR-12).
    /// </summary>
    public void MarkReturned(DateTime returnedAtUtc)
    {
        if (!IsActive)
        {
            throw new InvalidOperationException("Заемането вече е приключено.");
        }

        if (returnedAtUtc.Date < LoanDateUtc.Date)
        {
            throw new ArgumentException(
                "Датата на връщане не може да бъде преди датата на заемане.",
                nameof(returnedAtUtc));
        }

        ReturnedAtUtc = returnedAtUtc;
        Status = LoanStatus.Returned;
    }
}
