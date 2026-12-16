using LibraryManagement.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Persistence;

/// <summary>
/// Единствената точка, в която промените от repository-тата се записват в базата.
/// </summary>
internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly LibraryDbContext _db;

    public UnitOfWork(LibraryDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // Не разкриваме EF Core изключения към Application/Web слоевете.
            throw new PersistenceConflictException(
                "Промяната не можа да бъде записана поради конфликт с данните в базата.",
                ex);
        }
    }
}
