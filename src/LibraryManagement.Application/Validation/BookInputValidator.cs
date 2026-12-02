using LibraryManagement.Application.Models;
using LibraryManagement.Domain.Validation;

namespace LibraryManagement.Application.Validation;

/// <summary>
/// Проверява входните данни за книга (BR-18, BR-19, NFR-07).
/// Връща нормализирани стойности – без излишни интервали и с чист ISBN.
/// </summary>
public static class BookInputValidator
{
    public const int TitleMaxLength = 200;
    public const int AuthorMaxLength = 150;
    public const int CategoryMaxLength = 100;
    public const int IsbnMaxLength = 20;
    public const int DescriptionMaxLength = 2000;
    public const int EarliestPublishedYear = 1450;

    public static ValidationResult<BookInput> Validate(BookInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new List<ValidationError>();

        var title = TextInput.Clean(input.Title);
        var author = TextInput.Clean(input.Author);
        var category = TextInput.CleanOptional(input.Category);
        var description = TextInput.CleanOptional(input.Description);
        var isbn = IsbnValidator.Normalize(input.Isbn);
        var publishedYear = input.PublishedYear;
        var latestPublishedYear = DateTime.UtcNow.Year + 1;

        if (title.Length == 0)
        {
            errors.Add(new ValidationError(
                nameof(BookInput.Title),
                "Заглавието е задължително."));
        }
        else if (title.Length > TitleMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(BookInput.Title),
                $"Заглавието може да е до {TitleMaxLength} символа."));
        }

        if (author.Length == 0)
        {
            errors.Add(new ValidationError(
                nameof(BookInput.Author),
                "Авторът е задължителен."));
        }
        else if (author.Length > AuthorMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(BookInput.Author),
                $"Авторът може да е до {AuthorMaxLength} символа."));
        }

        if (category?.Length > CategoryMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(BookInput.Category),
                $"Категорията може да е до {CategoryMaxLength} символа."));
        }

        if (description?.Length > DescriptionMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(BookInput.Description),
                $"Описанието може да е до {DescriptionMaxLength} символа."));
        }

        if (isbn?.Length > IsbnMaxLength)
        {
            errors.Add(new ValidationError(
                nameof(BookInput.Isbn),
                $"ISBN може да е до {IsbnMaxLength} символа."));
        }
        else if (isbn is not null && !IsbnValidator.IsValid(isbn))
        {
            errors.Add(new ValidationError(
                nameof(BookInput.Isbn),
                "ISBN не е валиден. Въведете 10 или 13 цифри с вярна контролна цифра."));
        }

        if (publishedYear is < EarliestPublishedYear || publishedYear > latestPublishedYear)
        {
            errors.Add(new ValidationError(
                nameof(BookInput.PublishedYear),
                $"Годината на издаване трябва да е между {EarliestPublishedYear} и {latestPublishedYear}."));
        }

        var normalized = new BookInput(
            title,
            author,
            category,
            isbn,
            publishedYear,
            description);

        return new ValidationResult<BookInput>(normalized, errors);
    }
}
