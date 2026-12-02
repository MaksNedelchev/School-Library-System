using LibraryManagement.Application.Models;
using LibraryManagement.Application.Validation;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Tests.Application;

public class BookCopyInputValidatorTests
{
    [Fact]
    public void Validate_WithValidData_TrimsInventoryNumber()
    {
        var result = BookCopyInputValidator.Validate(
            new BookCopyInput("  ИНВ-001 ", BookCopyStatus.Available));

        Assert.True(result.IsValid);
        Assert.Equal("ИНВ-001", result.Value.InventoryNumber);
    }

    [Fact]
    public void Validate_WithoutInventoryNumber_ReturnsError()
    {
        var result = BookCopyInputValidator.Validate(
            new BookCopyInput("   ", BookCopyStatus.Available));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.Field == nameof(BookCopyInput.InventoryNumber));
    }

    [Fact]
    public void Validate_WithTooLongInventoryNumber_ReturnsError()
    {
        var result = BookCopyInputValidator.Validate(
            new BookCopyInput(new string('1', 51), BookCopyStatus.Available));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.Field == nameof(BookCopyInput.InventoryNumber));
    }

    [Fact]
    public void Validate_WithOnLoanStatus_ReturnsError()
    {
        var result = BookCopyInputValidator.Validate(
            new BookCopyInput("ИНВ-001", BookCopyStatus.OnLoan));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.Field == nameof(BookCopyInput.Status));
    }

    [Fact]
    public void Validate_WithUnknownStatus_ReturnsError()
    {
        var result = BookCopyInputValidator.Validate(
            new BookCopyInput("ИНВ-001", (BookCopyStatus)99));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.Field == nameof(BookCopyInput.Status));
    }
}
