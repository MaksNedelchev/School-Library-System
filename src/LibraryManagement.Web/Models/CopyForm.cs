using System.ComponentModel.DataAnnotations;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Web.Models;

/// <summary>Модел за редактиране на инвентарния номер и статуса на копие.</summary>
public sealed class CopyForm
{
    [Display(Name = "Инвентарен номер")]
    [Required(ErrorMessage = "Въведете инвентарен номер.")]
    [StringLength(50, ErrorMessage = "Инвентарният номер може да е до 50 символа.")]
    public string InventoryNumber { get; set; } = string.Empty;

    [Display(Name = "Статус")]
    public BookCopyStatus Status { get; set; } = BookCopyStatus.Available;
}
