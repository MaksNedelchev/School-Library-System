using System.ComponentModel.DataAnnotations;
using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using LibraryManagement.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Books;

public class DetailsModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public DetailsModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    public BookDetails? Book { get; private set; }

    [BindProperty]
    [Display(Name = "Инвентарен номер")]
    [Required(ErrorMessage = "Въведете инвентарен номер.")]
    [StringLength(50, ErrorMessage = "Инвентарният номер може да е до 50 символа.")]
    public string InventoryNumber { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Book = await _libraryService.GetBookAsync(id, cancellationToken);

        return Book is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        Book = await _libraryService.GetBookAsync(id, cancellationToken);

        if (Book is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _libraryService.AddCopyAsync(
            id,
            InventoryNumber,
            cancellationToken);

        if (!result.IsSuccess)
        {
            ModelState.AddServiceErrors(result.Errors);
            return Page();
        }

        TempData["Success"] =
            $"Копие „{InventoryNumber.Trim()}“ е добавено към „{Book.Title}“.";

        return RedirectToPage("/Books/Details", new { id });
    }
}
