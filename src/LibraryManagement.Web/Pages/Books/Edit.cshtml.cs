using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using LibraryManagement.Web.Infrastructure;
using LibraryManagement.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Books;

public class EditModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public EditModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    [BindProperty]
    public BookForm Input { get; set; } = new();

    public BookDetails? Book { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Book = await _libraryService.GetBookAsync(id, cancellationToken);

        if (Book is null)
        {
            return NotFound();
        }

        Input = BookForm.FromDetails(Book);
        return Page();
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

        var result = await _libraryService.UpdateBookAsync(
            id,
            Input.ToInput(),
            cancellationToken);

        if (!result.IsSuccess)
        {
            ModelState.AddServiceErrors(result.Errors, nameof(Input));
            return Page();
        }

        TempData["Success"] = $"Промените по „{Input.Title.Trim()}“ са запазени.";

        return RedirectToPage("/Books/Details", new { id });
    }
}
