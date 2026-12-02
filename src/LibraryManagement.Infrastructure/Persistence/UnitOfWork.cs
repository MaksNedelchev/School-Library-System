using LibraryManagement.Application.Abstractions.Persistence;

namespace LibraryManagement.Infrastructure.Persistence;

/// <summary>
/// Единствената точка, в която промените от repository-тата се записват в базата.
/// </summary>
internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly LibraryDbContext _db;

    public UnitOfWork(LibraryDbContext db) => _db = db;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
