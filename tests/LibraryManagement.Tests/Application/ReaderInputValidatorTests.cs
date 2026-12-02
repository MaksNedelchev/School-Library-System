using LibraryManagement.Application.Models;
using LibraryManagement.Application.Validation;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Tests.Application;

public class ReaderInputValidatorTests
{
    private static ReaderInput ValidReader() =>
        new("12345", "Иван", "Петров", "8А", ReaderType.Student, "ivan@example.com", true);

    [Fact]
    public void Validate_WithValidData_TrimsValues()
    {
        var result = ReaderInputValidator.Validate(
            new ReaderInput("  12345  ", "  Иван ", " Петров  ", " 8А ", ReaderType.Student, " ivan@example.com ", true));

        Assert.True(result.IsValid);
        Assert.Equal("12345", result.Value.SchoolNumber);
        Assert.Equal("Иван", result.Value.FirstName);
        Assert.Equal("Петров", result.Value.LastName);
        Assert.Equal("8А", result.Value.ClassName);
        Assert.Equal("ivan@example.com", result.Value.Email);
    }

    [Fact]
    public void Validate_WithoutOptionalFields_NormalizesThemToNull()
    {
        var result = ReaderInputValidator.Validate(
            new ReaderInput("12345", "Иван", "Петров", "  ", ReaderType.Teacher, "  ", true));

        Assert.True(result.IsValid);
        Assert.Null(result.Value.ClassName);
        Assert.Null(result.Value.Email);
    }

    [Fact]
    public void Validate_WithoutRequiredFields_ReturnsErrors()
    {
        var result = ReaderInputValidator.Validate(
            new ReaderInput(" ", "", " ", null, ReaderType.Student, null, true));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.SchoolNumber));
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.FirstName));
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.LastName));
    }

    [Fact]
    public void Validate_WithInvalidEmail_ReturnsError()
    {
        var result = ReaderInputValidator.Validate(
            ValidReader() with { Email = "not-an-email" });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.Email));
    }

    [Fact]
    public void Validate_WithUnknownReaderType_ReturnsError()
    {
        var result = ReaderInputValidator.Validate(
            ValidReader() with { Type = (ReaderType)99 });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.Type));
    }

    [Fact]
    public void Validate_WithTooLongSchoolNumber_ReturnsError()
    {
        var result = ReaderInputValidator.Validate(
            ValidReader() with { SchoolNumber = new string('1', 31) });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == nameof(ReaderInput.SchoolNumber));
    }
}
