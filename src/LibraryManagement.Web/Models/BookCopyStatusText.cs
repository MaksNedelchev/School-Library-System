using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Web.Models;

/// <summary>Български надписи и цветове за статусите на физическо копие.</summary>
public static class BookCopyStatusText
{
    public static string Label(BookCopyStatus status) =>
        status switch
        {
            BookCopyStatus.Available => "Налично",
            BookCopyStatus.OnLoan => "Заето",
            BookCopyStatus.Lost => "Изгубено",
            BookCopyStatus.Withdrawn => "Изтеглено",
            _ => "Неизвестно"
        };

    public static string BadgeClass(BookCopyStatus status) =>
        status switch
        {
            BookCopyStatus.Available => "success",
            BookCopyStatus.OnLoan => "info",
            BookCopyStatus.Lost => "danger",
            _ => "neutral"
        };
}
