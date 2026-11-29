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

    Task<int> CountTitlesAsync(CancellationToken cancellationToken = default);

    Task<int> CountCopiesAsync(CancellationToken cancellationToken = default);

    Task<int> CountAvailableCopiesAsync(CancellationToken cancellationToken = default);
}
