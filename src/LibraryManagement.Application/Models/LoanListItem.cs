namespace LibraryManagement.Application.Models;

/// <summary>
/// Данни за едно активно заемане, подготвени за визуализация.
/// </summary>
public sealed record LoanListItem(
    int Id,
    int BookCopyId,
    int ReaderId,
    string BookTitle,
    string InventoryNumber,
    string ReaderName,
    string ReaderSchoolNumber,
    DateTime LoanDateUtc,
    DateTime DueDateUtc,
    bool IsOverdue,
    int DaysOverdue);
