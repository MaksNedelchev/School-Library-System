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

    public IReadOnlyList<LoanListItem> Loans { get; private set; } =
        Array.Empty<LoanListItem>();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Loans = await _libraryService.GetActiveLoansAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostReturnAsync(
        int loanId,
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

        return RedirectToPage();
    }
}
