namespace LibraryManagement.Application.Models;

/// <summary>
/// Данни за един ред в каталога. Не съдържа EF Core зависимости,
/// за да може UI слоят да работи само с този модел.
/// </summary>
public sealed record BookListItem(
    int Id,
    string Title,
    string Author,
    string? Category,
    string? Isbn,
    int TotalCopies,
    int AvailableCopies);
