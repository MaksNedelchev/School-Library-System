using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Readers;

public class IndexModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public IndexModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    public IReadOnlyList<ReaderListItem> Readers { get; private set; } =
        Array.Empty<ReaderListItem>();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Readers = await _libraryService.GetReadersAsync(cancellationToken);
    }
}
