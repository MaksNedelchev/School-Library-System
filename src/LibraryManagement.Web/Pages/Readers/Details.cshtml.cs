using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Readers;

public class DetailsModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public DetailsModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    public ReaderDetails? Reader { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Reader = await _libraryService.GetReaderAsync(id, cancellationToken);

        return Reader is null ? NotFound() : Page();
    }
}
