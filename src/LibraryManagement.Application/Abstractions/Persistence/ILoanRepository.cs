using LibraryManagement.Domain.Entities;

namespace LibraryManagement.Application.Abstractions.Persistence;

/// <summary>
/// Достъп до данните за заеманията.
/// </summary>
public interface ILoanRepository
{
    /// <summary>Връща активните заемания с книгата и читателя, подредени по срок.</summary>
    Task<IReadOnlyList<Loan>> GetActiveAsync(
        CancellationToken cancellationToken = default);

    Task<int> CountActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>Брои активните заемания, чийто срок е изтекъл към дадена дата.</summary>
    Task<int> CountOverdueAsync(
        DateTime asOfUtc,
        CancellationToken cancellationToken = default);
}
