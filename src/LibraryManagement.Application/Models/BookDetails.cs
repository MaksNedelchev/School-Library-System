using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Models;

/// <summary>Пълни данни за книга заедно с нейните физически копия.</summary>
public sealed record BookDetails(
    int Id,
    string Title,
    string Author,
    string? Category,
    string? Isbn,
    int? PublishedYear,
    string? Description,
    DateTime CreatedAtUtc,
    IReadOnlyList<BookCopyItem> Copies)
{
    public int TotalCopies => Copies.Count;

    public int AvailableCopies =>
        Copies.Count(copy => copy.Status == BookCopyStatus.Available);
}
