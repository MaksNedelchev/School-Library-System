namespace LibraryManagement.Domain.Policies;

/// <summary>
/// Бизнес правила за срок и лимити на заеманията (BR-03 и BR-04).
/// Стойностите са на едно място, за да не се разминават между слоевете.
/// </summary>
public static class LoanPolicy
{
    /// <summary>Стандартен срок за заемане в календарни дни (BR-04).</summary>
    public const int LoanPeriodDays = 14;

    /// <summary>Максимален брой активни заемания за един читател (BR-03).</summary>
    public const int MaxActiveLoansPerReader = 3;

    /// <summary>
    /// Изчислява крайния срок за връщане. Работим с дати без час,
    /// затова резултатът е в 00:00 UTC на съответния ден.
    /// </summary>
    public static DateTime CalculateDueDate(DateTime loanDateUtc) =>
        loanDateUtc.Date.AddDays(LoanPeriodDays);
}
