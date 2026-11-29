using System.ComponentModel.DataAnnotations.Schema;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Domain.Entities;

/// <summary>
/// Библиографски запис в каталога. Един <see cref="Book"/> описва заглавието,
/// а физическите бройки се пазят като отделни <see cref="BookCopy"/> записи.
/// </summary>
public class Book
{
    public int Id { get; set; }

    /// <summary>Заглавие на книгата (задължително, BR-18).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Автор на книгата (задължително, BR-18).</summary>
    public string Author { get; set; } = string.Empty;

    public string? Category { get; set; }

    public string? Isbn { get; set; }

    public int? PublishedYear { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Всички физически копия на заглавието.</summary>
    public ICollection<BookCopy> Copies { get; set; } = new List<BookCopy>();

    /// <summary>Общ брой копия (изчислява се, не се пази в базата).</summary>
    [NotMapped]
    public int TotalCopies => Copies.Count;

    /// <summary>Брой копия, които могат да бъдат заети в момента (FR-06).</summary>
    [NotMapped]
    public int AvailableCopies =>
        Copies.Count(copy => copy.Status == BookCopyStatus.Available);
}
