using System.ComponentModel.DataAnnotations.Schema;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Domain.Entities;

/// <summary>
/// Едно физическо копие на книга. Наличността се проследява на ниво копие,
/// а не като общ брой в <see cref="Book"/>. Така системата знае точно кое копие е заето.
/// </summary>
public class BookCopy
{
    public int Id { get; set; }

    public int BookId { get; set; }

    public Book Book { get; set; } = null!;

    /// <summary>Уникален инвентарен номер на копието (BR-22 за читатели, аналогично за копия).</summary>
    public string InventoryNumber { get; set; } = string.Empty;

    public BookCopyStatus Status { get; set; } = BookCopyStatus.Available;

    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>История на заеманията на това конкретно копие.</summary>
    public ICollection<Loan> Loans { get; set; } = new List<Loan>();

    [NotMapped]
    public bool IsAvailable => Status == BookCopyStatus.Available;

    /// <summary>Маркира копието като заето (извиква се при регистриране на заемане).</summary>
    public void MarkAsLoaned()
    {
        if (!IsAvailable)
        {
            throw new InvalidOperationException("Копието не е налично и не може да бъде заето.");
        }

        Status = BookCopyStatus.OnLoan;
    }

    /// <summary>Връща копието в наличност (извиква се при регистриране на връщане).</summary>
    public void MarkAsReturned()
    {
        if (Status != BookCopyStatus.OnLoan)
        {
            throw new InvalidOperationException("Само заето копие може да бъде върнато.");
        }

        Status = BookCopyStatus.Available;
    }

    /// <summary>
    /// Ръчна промяна на статуса (например при изгубване или изтегляне от фонда).
    /// Статус „Заето“ се задава само чрез регистриране на заемане.
    /// </summary>
    public void ChangeStatus(BookCopyStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
        {
            throw new ArgumentOutOfRangeException(
                nameof(newStatus),
                newStatus,
                "Неизвестен статус на копие.");
        }

        if (Status == BookCopyStatus.OnLoan)
        {
            throw new InvalidOperationException(
                "Статусът на заето копие не може да се променя, докато не бъде върнато.");
        }

        if (newStatus == BookCopyStatus.OnLoan)
        {
            throw new InvalidOperationException(
                "Статус „Заето“ се задава само чрез регистриране на заемане.");
        }

        Status = newStatus;
    }
}
