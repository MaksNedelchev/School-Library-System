using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using LibraryManagement.Web.Infrastructure;
using LibraryManagement.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Readers;

public class EditModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public EditModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    [BindProperty]
    public ReaderForm Input { get; set; } = new();

    public ReaderDetails? Reader { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Reader = await _libraryService.GetReaderAsync(id, cancellationToken);

        if (Reader is null)
        {
            return NotFound();
        }

        Input = ReaderForm.FromDetails(Reader);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        Reader = await _libraryService.GetReaderAsync(id, cancellationToken);

        if (Reader is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _libraryService.UpdateReaderAsync(
            id,
            Input.ToInput(),
            cancellationToken);

        if (!result.IsSuccess)
        {
            ModelState.AddServiceErrors(result.Errors, nameof(Input));
            return Page();
        }

        TempData["Success"] =
            $"Промените по „{Input.FirstName.Trim()} {Input.LastName.Trim()}“ са запазени.";

        return RedirectToPage("/Readers/Details", new { id });
    }
}
