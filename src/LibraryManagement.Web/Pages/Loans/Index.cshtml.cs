using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryManagement.Web.Pages.Loans;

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
    public bool OverdueOnly { get; set; }

    public IReadOnlyList<LoanListItem> Loans { get; private set; } =
        Array.Empty<LoanListItem>();

    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);

    public bool HasFilters => HasSearch || OverdueOnly;

    public int OverdueCount => Loans.Count(loan => loan.IsOverdue);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Loans = await _libraryService.GetActiveLoansAsync(
            Search,
            OverdueOnly,
            cancellationToken);
    }

    public async Task<IActionResult> OnPostReturnAsync(
        int loanId,
        string? search,
        bool overdueOnly,
        CancellationToken cancellationToken)
    {
        var result = await _libraryService.ReturnAsync(loanId, cancellationToken);

        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Errors.Count > 0
                ? result.Errors[0].Message
                : "Връщането не беше успешно.";
        }
        else
        {
            TempData["Success"] = "Заемането е приключено и екземплярът отново е наличен.";
        }

        return RedirectToPage(new
        {
            search = string.IsNullOrWhiteSpace(search) ? null : search,
            overdueOnly = overdueOnly ? "true" : null
        });
    }
}
