namespace LibraryManagement.Application.Models;

/// <summary>
/// Резултат от валидация: нормализирана стойност и списък с грешки.
/// Нормализирането (trim, ISBN без тирета) се прави на едно място,
/// за да не се разминават данните в базата и в UI.
/// </summary>
public sealed record ValidationResult<T>(T Value, IReadOnlyList<ValidationError> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
