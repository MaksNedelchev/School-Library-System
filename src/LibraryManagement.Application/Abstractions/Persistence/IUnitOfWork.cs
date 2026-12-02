namespace LibraryManagement.Application.Abstractions.Persistence;

/// <summary>
/// Записва промените, натрупани от repository-тата в рамките на една заявка.
/// Така Application слоят не зависи от EF Core <c>DbContext</c>.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
