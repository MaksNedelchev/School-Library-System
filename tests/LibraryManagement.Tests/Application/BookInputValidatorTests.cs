using LibraryManagement.Application.Models;
using LibraryManagement.Application.Validation;

namespace LibraryManagement.Tests.Application;

public class BookInputValidatorTests
{
    private static BookInput ValidBook() =>
        new("Под игото", "Иван Вазов", "Класика", "978-0-306-40615-7", 1894, "Роман.");

    [Fact]
    public void Validate_WithValidData_ReturnsNormalizedValues()
    {
        var result = BookInputValidator.Validate(
            new BookInput("  Под игото  ", "  Иван Вазов ", "  Класика ", " 978-0-306-40615-7 ", 1894, "  Роман.  "));

        Assert.True(result.IsValid);
        Assert.Equal("Под игото", result.Value.Title);
        Assert.Equal("Иван Вазов", result.Value.Author);
        Assert.Equal("Класика", result.Value.Category);
        Assert.Equal("9780306406157", result.Value.Isbn);
        Assert.Equal("Роман.", result.Value.Description);
    }

    [Fact]
    public void Validate_WithFullyValidBook_ReturnsNoErrors()
    {
        var result = BookInputValidator.Validate(ValidBook());

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WithoutOptionalFields_NormalizesThemToNull()
    {
        var result = BookInputValidator.Validate(
            new BookInput("Заглавие", "Автор", "  ", "  ", null, null));

        Assert.True(result.IsValid);
        Assert.Null(result.Value.Category);
        Assert.Null(result.Value.Isbn);
        Assert.Null(result.Value.Description);
    }

    [Fact]
    public void Validate_WithoutTitleAndAuthor_ReturnsErrorsForBoth()
    {
        var result = BookInputValidator.Validate(
            new BookInput("   ", "", null, null, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == nameof(BookInput.Title));
        Assert.Contains(result.Errors, error => error.Field == nameof(BookInput.Author));
    }

    [Fact]
    public void Validate_WithTooLongTitle_ReturnsError()
    {
        var result = BookInputValidator.Validate(
            new BookInput(new string('а', 201), "Автор", null, null, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == nameof(BookInput.Title));
    }

    [Fact]
    public void Validate_WithInvalidIsbn_ReturnsError()
    {
        var result = BookInputValidator.Validate(
            new BookInput("Заглавие", "Автор", null, "9780306406158", null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == nameof(BookInput.Isbn));
    }

    [Theory]
    [InlineData(1200)]
    [InlineData(3000)]
    public void Validate_WithUnrealisticPublishedYear_ReturnsError(int year)
    {
        var result = BookInputValidator.Validate(
            new BookInput("Заглавие", "Автор", null, null, year, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == nameof(BookInput.PublishedYear));
    }
}
