using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Models;

/// <summary>Едно физическо копие в страницата с детайли на книга.</summary>
public sealed record BookCopyItem(
    int Id,
    string InventoryNumber,
    BookCopyStatus Status,
    bool IsOnLoan,
    DateTime AddedAtUtc);
