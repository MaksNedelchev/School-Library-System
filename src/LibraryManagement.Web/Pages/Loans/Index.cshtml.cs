using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Loans;

public class IndexModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public IndexModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    public IReadOnlyList<LoanListItem> Loans { get; private set; } =
        Array.Empty<LoanListItem>();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Loans = await _libraryService.GetActiveLoansAsync(cancellationToken);
    }
}
