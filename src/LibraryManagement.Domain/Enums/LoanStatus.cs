namespace LibraryManagement.Domain.Enums;

/// <summary>
/// Жизнен цикъл на едно заемане.
/// </summary>
public enum LoanStatus
{
    /// <summary>Заемането е активно – книгата още не е върната.</summary>
    Active = 0,

    /// <summary>Заемането е приключено успешно с връщане.</summary>
    Returned = 1,

    /// <summary>Книгата е обявена за изгубена, докато е била заета.</summary>
    Lost = 2
}
