namespace LibraryManagement.Domain.Enums;

/// <summary>
/// Състояние на едно физическо копие на книга.
/// </summary>
public enum BookCopyStatus
{
    /// <summary>Копието е в библиотеката и може да бъде заето.</summary>
    Available = 0,

    /// <summary>Копието е заето в момента.</summary>
    OnLoan = 1,

    /// <summary>Копието е изгубено и не участва в наличностите.</summary>
    Lost = 2,

    /// <summary>Копието е изтеглено от библиотечния фонд.</summary>
    Withdrawn = 3
}
