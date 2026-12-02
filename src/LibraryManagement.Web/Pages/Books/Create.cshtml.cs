using LibraryManagement.Application.Abstractions;
using LibraryManagement.Web.Infrastructure;
using LibraryManagement.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Books;

public class CreateModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public CreateModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    [BindProperty]
    public BookForm Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _libraryService.CreateBookAsync(
            Input.ToInput(),
            cancellationToken);

        if (!result.IsSuccess)
        {
            ModelState.AddServiceErrors(result.Errors, nameof(Input));
            return Page();
        }

        TempData["Success"] =
            $"Книгата „{Input.Title.Trim()}“ е добавена. Сега можете да регистрирате нейните копия.";

        return RedirectToPage("/Books/Details", new { id = result.Value });
    }
}
