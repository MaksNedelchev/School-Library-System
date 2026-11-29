using LibraryManagement.Application.Models;

namespace LibraryManagement.Application.Abstractions;

/// <summary>
/// Основен вход към бизнес логиката на библиотеката.
/// UI слоят (Razor Pages) говори само с този интерфейс и не познава EF Core.
/// </summary>
public interface ILibraryService
{
    Task<DashboardStats> GetDashboardStatsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Търси книги по заглавие, автор или категория.
    /// Празна или липсваща дума връща целия каталог.
    /// </summary>
    Task<IReadOnlyList<BookListItem>> SearchBooksAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReaderListItem>> GetReadersAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LoanListItem>> GetActiveLoansAsync(
        CancellationToken cancellationToken = default);
}
