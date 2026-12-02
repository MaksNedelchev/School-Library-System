namespace LibraryManagement.Application.Models;

/// <summary>
/// Активно заемане, показано в профила на читателя.
/// Не съдържа данни за читателя, защото те вече са известни на страницата.
/// </summary>
public sealed record ReaderLoanItem(
    int LoanId,
    string BookTitle,
    string InventoryNumber,
    DateTime LoanDateUtc,
    DateTime DueDateUtc,
    bool IsOverdue,
    int DaysOverdue);
