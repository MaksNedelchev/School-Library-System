using System.ComponentModel.DataAnnotations;
using LibraryManagement.Application.Models;

namespace LibraryManagement.Web.Models;

/// <summary>
/// Модел на формата за книга. DataAnnotations дават бърза проверка в браузъра,
/// а <c>LibraryService</c> прилага и бизнес правилата (ISBN, уникалност, година).
/// </summary>
public sealed class BookForm
{
    [Display(Name = "Заглавие")]
    [Required(ErrorMessage = "Въведете заглавие.")]
    [StringLength(200, ErrorMessage = "Заглавието може да е до 200 символа.")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Автор")]
    [Required(ErrorMessage = "Въведете автор.")]
    [StringLength(150, ErrorMessage = "Авторът може да е до 150 символа.")]
    public string Author { get; set; } = string.Empty;

    [Display(Name = "Категория")]
    [StringLength(100, ErrorMessage = "Категорията може да е до 100 символа.")]
    public string? Category { get; set; }

    [Display(Name = "ISBN")]
    [StringLength(20, ErrorMessage = "ISBN може да е до 20 символа.")]
    public string? Isbn { get; set; }

    [Display(Name = "Година на издаване")]
    [Range(1450, 2100, ErrorMessage = "Годината трябва да е между 1450 и 2100.")]
    public int? PublishedYear { get; set; }

    [Display(Name = "Описание")]
    [StringLength(2000, ErrorMessage = "Описанието може да е до 2000 символа.")]
    public string? Description { get; set; }

    public BookInput ToInput() =>
        new(Title, Author, Category, Isbn, PublishedYear, Description);

    public static BookForm FromDetails(BookDetails book) =>
        new()
        {
            Title = book.Title,
            Author = book.Author,
            Category = book.Category,
            Isbn = book.Isbn,
            PublishedYear = book.PublishedYear,
            Description = book.Description
        };
}
