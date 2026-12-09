namespace LibraryManagement.Application.Models;

/// <summary>
/// Налично физическо копие, подготвено за избор във формата за заемане.
/// </summary>
public sealed record AvailableCopyItem(
    int Id,
    string BookTitle,
    string Author,
    string InventoryNumber);
