using LibraryManagement.Domain.Entities;

namespace LibraryManagement.Application.Abstractions.Persistence;

/// <summary>
/// Достъп до данните за книгите. Интерфейсът е в Application слоя,
/// а реализацията – в Infrastructure, за да не зависи бизнес логиката от EF Core.
/// </summary>
public interface IBookRepository
{
    /// <summary>Връща всички книги с техните копия, подредени по заглавие.</summary>
    Task<IReadOnlyList<Book>> GetCatalogAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Връща книга с копията ѝ за страницата с детайли.
    /// Записът се проследява от EF Core, за да може да бъде редактиран.
    /// </summary>
    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Връща копие заедно със заглавието на книгата му.</summary>
    Task<BookCopy?> GetCopyByIdAsync(int copyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Връща всички налични копия с данните на книгата им,
    /// подредени по заглавие и инвентарен номер – за избор при заемане.
    /// </summary>
    Task<IReadOnlyList<BookCopy>> GetAvailableCopiesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверява дали ISBN вече е използван от друга книга.
    /// Сравнението е без значение от главни/малки букви.
    /// </summary>
    Task<bool> IsbnExistsAsync(
        string isbn,
        int? excludeBookId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверява дали инвентарният номер вече е използван от друго копие.
    /// Сравнението е без значение от главни/малки букви.
    /// </summary>
    Task<bool> InventoryNumberExistsAsync(
        string inventoryNumber,
        int? excludeCopyId = null,
        CancellationToken cancellationToken = default);

    void Add(Book book);

    void AddCopy(BookCopy copy);

    Task<int> CountTitlesAsync(CancellationToken cancellationToken = default);

    Task<int> CountCopiesAsync(CancellationToken cancellationToken = default);

    Task<int> CountAvailableCopiesAsync(CancellationToken cancellationToken = default);
}
