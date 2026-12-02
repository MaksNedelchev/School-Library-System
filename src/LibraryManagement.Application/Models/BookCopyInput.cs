using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Models;

/// <summary>
/// Данни за физическо копие. Инвентарният номер е уникален за цялата библиотека.
/// </summary>
public sealed record BookCopyInput(
    string InventoryNumber,
    BookCopyStatus Status);
