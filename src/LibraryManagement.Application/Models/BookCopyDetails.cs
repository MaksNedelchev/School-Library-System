using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Models;

/// <summary>Данни за страницата за редактиране на копие.</summary>
public sealed record BookCopyDetails(
    int Id,
    int BookId,
    string BookTitle,
    string InventoryNumber,
    BookCopyStatus Status)
{
    /// <summary>Заето копие не се редактира, докато не бъде върнато.</summary>
    public bool CanEdit => Status != BookCopyStatus.OnLoan;
}
