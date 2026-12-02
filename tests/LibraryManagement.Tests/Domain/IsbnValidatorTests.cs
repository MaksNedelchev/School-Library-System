using LibraryManagement.Domain.Validation;

namespace LibraryManagement.Tests.Domain;

public class IsbnValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValid_WhenEmpty_ReturnsTrue(string? isbn)
    {
        Assert.True(IsbnValidator.IsValid(isbn));
    }

    [Theory]
    [InlineData("0-306-40615-2")]
    [InlineData("0306406152")]
    [InlineData("978-0-306-40615-7")]
    [InlineData("9780306406157")]
    [InlineData("0-8044-2957-X")]
    public void IsValid_WithValidChecksum_ReturnsTrue(string isbn)
    {
        Assert.True(IsbnValidator.IsValid(isbn));
    }

    [Theory]
    [InlineData("9780306406158")]
    [InlineData("0306406153")]
    [InlineData("12345")]
    [InlineData("97803064061A7")]
    public void IsValid_WithInvalidValue_ReturnsFalse(string isbn)
    {
        Assert.False(IsbnValidator.IsValid(isbn));
    }

    [Fact]
    public void Normalize_RemovesSeparatorsAndUppercases()
    {
        Assert.Equal("030640615X", IsbnValidator.Normalize(" 0-306-40615-x "));
    }

    [Fact]
    public void Normalize_WhenEmpty_ReturnsNull()
    {
        Assert.Null(IsbnValidator.Normalize("  "));
    }
}
