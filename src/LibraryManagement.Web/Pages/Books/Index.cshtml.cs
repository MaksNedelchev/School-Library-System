using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Books;

public class IndexModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public IndexModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool OnlyAvailable { get; set; }

    public IReadOnlyList<BookListItem> Books { get; private set; } =
        Array.Empty<BookListItem>();

    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);

    public bool HasFilters => HasSearch || OnlyAvailable;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Books = await _libraryService.SearchBooksAsync(
            Search,
            OnlyAvailable,
            cancellationToken);
    }
}
