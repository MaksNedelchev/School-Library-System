using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Tests.Domain;

public class BookCopyTests
{
    [Fact]
    public void NewCopy_IsAvailable()
    {
        var copy = new BookCopy();

        Assert.True(copy.IsAvailable);
        Assert.Equal(BookCopyStatus.Available, copy.Status);
    }

    [Fact]
    public void MarkAsLoaned_ChangesStatusToOnLoan()
    {
        var copy = new BookCopy();

        copy.MarkAsLoaned();

        Assert.False(copy.IsAvailable);
        Assert.Equal(BookCopyStatus.OnLoan, copy.Status);
    }

    [Fact]
    public void MarkAsLoaned_WhenAlreadyOnLoan_Throws()
    {
        var copy = new BookCopy();
        copy.MarkAsLoaned();

        Assert.Throws<InvalidOperationException>(() => copy.MarkAsLoaned());
    }

    [Fact]
    public void MarkAsReturned_WhenOnLoan_BecomesAvailable()
    {
        var copy = new BookCopy();
        copy.MarkAsLoaned();

        copy.MarkAsReturned();

        Assert.True(copy.IsAvailable);
    }

    [Fact]
    public void MarkAsReturned_WhenNotOnLoan_Throws()
    {
        var copy = new BookCopy();

        Assert.Throws<InvalidOperationException>(() => copy.MarkAsReturned());
    }
}
