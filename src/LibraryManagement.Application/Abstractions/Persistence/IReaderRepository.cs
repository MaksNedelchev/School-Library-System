using LibraryManagement.Domain.Entities;

namespace LibraryManagement.Application.Abstractions.Persistence;

/// <summary>
/// Достъп до данните за читателите.
/// </summary>
public interface IReaderRepository
{
    /// <summary>
    /// Връща всички читатели заедно с активните им заемания,
    /// за да може списъкът да покаже текущата натовареност.
    /// </summary>
    Task<IReadOnlyList<Reader>> GetAllWithActiveLoansAsync(
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
