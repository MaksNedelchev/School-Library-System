namespace LibraryManagement.Domain.Validation;

/// <summary>
/// Нормализира и проверява ISBN-10 и ISBN-13.
/// ISBN не е задължително поле, но когато е въведен, трябва да е валиден.
/// </summary>
public static class IsbnValidator
{
    /// <summary>
    /// Премахва тиретата и интервалите и връща ISBN с главни букви.
    /// Връща <c>null</c>, когато стойността е празна.
    /// </summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var characters = value
            .Where(character => character != '-' && !char.IsWhiteSpace(character))
            .ToArray();

        return new string(characters).ToUpperInvariant();
    }

    /// <summary>
    /// Проверява дали ISBN е валиден. Празната стойност се приема за валидна,
    /// защото полето е незадължително.
    /// </summary>
    public static bool IsValid(string? value)
    {
        var normalized = Normalize(value);

        if (normalized is null)
        {
            return true;
        }

        return normalized.Length switch
        {
            10 => HasValidIsbn10Checksum(normalized),
            13 => HasValidIsbn13Checksum(normalized),
            _ => false
        };
    }

    private static bool HasValidIsbn10Checksum(string isbn)
    {
        var sum = 0;

        for (var index = 0; index < isbn.Length; index++)
        {
            var character = isbn[index];
            int digit;

            if (index == 9 && character == 'X')
            {
                digit = 10;
            }
            else if (char.IsAsciiDigit(character))
            {
                digit = character - '0';
            }
            else
            {
                return false;
            }

            sum += (10 - index) * digit;
        }

        return sum % 11 == 0;
    }

    private static bool HasValidIsbn13Checksum(string isbn)
    {
        var sum = 0;

        for (var index = 0; index < isbn.Length; index++)
        {
            if (!char.IsAsciiDigit(isbn[index]))
            {
                return false;
            }

            var digit = isbn[index] - '0';
            sum += index % 2 == 0 ? digit : digit * 3;
        }

        return sum % 10 == 0;
    }
}
