namespace LibraryManagement.Application.Abstractions.Persistence;

/// <summary>
/// Хвърля се, когато записът в базата наруши ограничение (например уникален индекс).
/// Application слоят хваща това изключение и връща разбираемо съобщение на потребителя,
/// без да зависи от EF Core.
/// </summary>
public sealed class PersistenceConflictException : Exception
{
    public PersistenceConflictException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
