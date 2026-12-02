using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using LibraryManagement.Web.Infrastructure;
using LibraryManagement.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Books.Copies;

public class EditModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public EditModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    public BookCopyDetails? Copy { get; private set; }

    [BindProperty]
    public CopyForm Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Copy = await _libraryService.GetCopyAsync(id, cancellationToken);

        if (Copy is null)
        {
            return NotFound();
        }

        Input = new CopyForm
        {
            InventoryNumber = Copy.InventoryNumber,
            Status = Copy.Status
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        Copy = await _libraryService.GetCopyAsync(id, cancellationToken);

        if (Copy is null)
        {
            return NotFound();
        }

        if (!Copy.CanEdit)
        {
            ModelState.AddModelError(
                string.Empty,
                "Заето копие не може да се редактира, докато не бъде върнато.");
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _libraryService.UpdateCopyAsync(
            id,
            new BookCopyInput(Input.InventoryNumber, Input.Status),
            cancellationToken);

        if (!result.IsSuccess)
        {
            ModelState.AddServiceErrors(result.Errors, nameof(Input));
            return Page();
        }

        TempData["Success"] = $"Копие „{Input.InventoryNumber.Trim()}“ е обновено.";

        return RedirectToPage("/Books/Details", new { id = Copy.BookId });
    }
}
