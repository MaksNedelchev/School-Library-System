using LibraryManagement.Application.Models;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Validation;

/// <summary>
/// Проверява данните за физическо копие. Инвентарният номер е уникален
/// и се проверява отделно срещу базата.
/// </summary>
public static class BookCopyInputValidator
{
    public const int InventoryNumberMaxLength = 50;

    public static ValidationResult<BookCopyInput> Validate(BookCopyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new List<ValidationError>();

        var inventoryNumber = TextInput.Clean(input.InventoryNumber);

        if (inventoryNumber.Length == 0)
        {
            errors.Add(new ValidationError(
                nameof(BookCopyInput.InventoryNumber),
                "Инвентарният номер е задължителен."));
        }
        else if (inventoryNumber.Length > InventoryNumberMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(BookCopyInput.InventoryNumber),
                $"Инвентарният номер може да е до {InventoryNumberMaxLength} символа."));
        }

        if (!Enum.IsDefined(input.Status))
        {
            errors.Add(new ValidationError(
                nameof(BookCopyInput.Status),
                "Изберете валиден статус на копието."));
        }
        else if (input.Status == BookCopyStatus.OnLoan)
        {
            errors.Add(new ValidationError(
                nameof(BookCopyInput.Status),
                "Статус „Заето“ се задава само чрез регистриране на заемане."));
        }

        var normalized = new BookCopyInput(inventoryNumber, input.Status);

        return new ValidationResult<BookCopyInput>(normalized, errors);
    }
}
