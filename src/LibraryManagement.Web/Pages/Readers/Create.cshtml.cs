using LibraryManagement.Application.Abstractions;
using LibraryManagement.Web.Infrastructure;
using LibraryManagement.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Readers;

public class CreateModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public CreateModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    [BindProperty]
    public ReaderForm Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _libraryService.CreateReaderAsync(
            Input.ToInput(),
            cancellationToken);

        if (!result.IsSuccess)
        {
            ModelState.AddServiceErrors(result.Errors, nameof(Input));
            return Page();
        }

        TempData["Success"] =
            $"Читателят „{Input.FirstName.Trim()} {Input.LastName.Trim()}“ е регистриран.";

        return RedirectToPage("/Readers/Details", new { id = result.Value });
    }
}
