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
    /// Търси книги по заглавие, автор или категория. Всяка дума от заявката
    /// трябва да се среща в някое от тези полета. Празна заявка връща целия каталог.
    /// При <paramref name="onlyAvailable"/> се връщат само заглавия с налично копие.
    /// </summary>
    Task<IReadOnlyList<BookListItem>> SearchBooksAsync(
        string? searchTerm,
        bool onlyAvailable = false,
        CancellationToken cancellationToken = default);

    Task<BookDetails?> GetBookAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<OperationResult<int>> CreateBookAsync(
        BookInput input,
        CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateBookAsync(
        int id,
        BookInput input,
        CancellationToken cancellationToken = default);

    Task<OperationResult<int>> AddCopyAsync(
        int bookId,
        string inventoryNumber,
        CancellationToken cancellationToken = default);

    Task<BookCopyDetails?> GetCopyAsync(
        int copyId,
        CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateCopyAsync(
        int copyId,
        BookCopyInput input,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReaderListItem>> GetReadersAsync(
        CancellationToken cancellationToken = default);

    Task<ReaderDetails?> GetReaderAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<OperationResult<int>> CreateReaderAsync(
        ReaderInput input,
        CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateReaderAsync(
        int id,
        ReaderInput input,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Връща активните заемания към текущата дата. Може да се филтрира
    /// по текст (книга, инвентарен номер или читател) и само просрочените.
    /// </summary>
    Task<IReadOnlyList<LoanListItem>> GetActiveLoansAsync(
        string? searchTerm = null,
        bool onlyOverdue = false,
        CancellationToken cancellationToken = default);

    /// <summary>Връща копията, които в момента са свободни за заемане.</summary>
    Task<IReadOnlyList<AvailableCopyItem>> GetAvailableCopiesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Регистрира заемане, ако читателят е активен, няма просрочени заемания,
    /// има свободен лимит и избраното копие е налично. Връща ID на новото заемане.
    /// </summary>
    Task<OperationResult<int>> BorrowAsync(
        int readerId,
        int bookCopyId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Приключва активно заемане и връща копието в наличност.
    /// </summary>
    Task<OperationResult> ReturnAsync(
        int loanId,
        CancellationToken cancellationToken = default);
}
