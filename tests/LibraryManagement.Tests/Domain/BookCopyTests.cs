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

    [Fact]
    public void ChangeStatus_ToLost_UpdatesStatus()
    {
        var copy = new BookCopy();

        copy.ChangeStatus(BookCopyStatus.Lost);

        Assert.Equal(BookCopyStatus.Lost, copy.Status);
        Assert.False(copy.IsAvailable);
    }

    [Fact]
    public void ChangeStatus_ToOnLoan_Throws()
    {
        var copy = new BookCopy();

        Assert.Throws<InvalidOperationException>(
            () => copy.ChangeStatus(BookCopyStatus.OnLoan));
    }

    [Fact]
    public void ChangeStatus_WhenOnLoan_Throws()
    {
        var copy = new BookCopy();
        copy.MarkAsLoaned();

        Assert.Throws<InvalidOperationException>(
            () => copy.ChangeStatus(BookCopyStatus.Lost));
    }
}
