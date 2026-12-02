namespace LibraryManagement.Application.Models;

/// <summary>
/// Данни, въведени от формата за книга. Използва се както при създаване,
/// така и при редактиране. Валидацията е в <c>BookInputValidator</c>.
/// </summary>
public sealed record BookInput(
    string Title,
    string Author,
    string? Category,
    string? Isbn,
    int? PublishedYear,
    string? Description);
