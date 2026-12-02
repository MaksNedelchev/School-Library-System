using System.Net.Mail;
using LibraryManagement.Application.Models;

namespace LibraryManagement.Application.Validation;

/// <summary>
/// Проверява входните данни за читател. Уникалността на училищния номер
/// се проверява отделно в <c>LibraryService</c>, защото изисква база данни.
/// </summary>
public static class ReaderInputValidator
{
    public const int SchoolNumberMaxLength = 30;
    public const int NameMaxLength = 80;
    public const int ClassNameMaxLength = 20;
    public const int EmailMaxLength = 150;

    public static ValidationResult<ReaderInput> Validate(ReaderInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new List<ValidationError>();

        var schoolNumber = TextInput.Clean(input.SchoolNumber);
        var firstName = TextInput.Clean(input.FirstName);
        var lastName = TextInput.Clean(input.LastName);
        var className = TextInput.CleanOptional(input.ClassName);
        var email = TextInput.CleanOptional(input.Email);

        if (schoolNumber.Length == 0)
        {
            errors.Add(new ValidationError(
                nameof(ReaderInput.SchoolNumber),
                "Училищният номер е задължителен."));
        }
        else if (schoolNumber.Length > SchoolNumberMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(ReaderInput.SchoolNumber),
                $"Училищният номер може да е до {SchoolNumberMaxLength} символа."));
        }

        if (firstName.Length == 0)
        {
            errors.Add(new ValidationError(
                nameof(ReaderInput.FirstName),
                "Собственото име е задължително."));
        }
        else if (firstName.Length > NameMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(ReaderInput.FirstName),
                $"Собственото име може да е до {NameMaxLength} символа."));
        }

        if (lastName.Length == 0)
        {
            errors.Add(new ValidationError(
                nameof(ReaderInput.LastName),
                "Фамилията е задължителна."));
        }
        else if (lastName.Length > NameMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(ReaderInput.LastName),
                $"Фамилията може да е до {NameMaxLength} символа."));
        }

        if (className?.Length > ClassNameMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(ReaderInput.ClassName),
                $"Класът може да е до {ClassNameMaxLength} символа."));
        }

        if (email is not null)
        {
            if (email.Length > EmailMaxLength)
            {
                errors.Add(new ValidationError(
                    nameof(ReaderInput.Email),
                    $"Имейлът може да е до {EmailMaxLength} символа."));
            }
            else if (!MailAddress.TryCreate(email, out _))
            {
                errors.Add(new ValidationError(
                    nameof(ReaderInput.Email),
                    "Имейлът не е валиден."));
            }
        }

        if (!Enum.IsDefined(input.Type))
        {
            errors.Add(new ValidationError(
                nameof(ReaderInput.Type),
                "Изберете вид на читателя."));
        }

        var normalized = new ReaderInput(
            schoolNumber,
            firstName,
            lastName,
            className,
            input.Type,
            email,
            input.IsActive);

        return new ValidationResult<ReaderInput>(normalized, errors);
    }
}
