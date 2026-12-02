using LibraryManagement.Domain.Entities;

namespace LibraryManagement.Application.Abstractions.Persistence;

/// <summary>
/// Достъп до данните за читателите. Училищният номер е уникален (BR-22).
/// </summary>
public interface IReaderRepository
{
    /// <summary>Връща всички читатели с активните им заемания, подредени по фамилия.</summary>
    Task<IReadOnlyList<Reader>> GetAllWithActiveLoansAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Връща читател с активните му заемания (включително книгата и копието).
    /// Записът се проследява от EF Core, за да може да бъде редактиран.
    /// </summary>
    Task<Reader?> GetByIdWithActiveLoansAsync(
        int id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверява дали училищният номер вече е зает от друг читател.
    /// Сравнението е без значение от главни/малки букви.
    /// </summary>
    Task<bool> SchoolNumberExistsAsync(
        string schoolNumber,
        int? excludeReaderId = null,
        CancellationToken cancellationToken = default);

    void Add(Reader reader);

    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
