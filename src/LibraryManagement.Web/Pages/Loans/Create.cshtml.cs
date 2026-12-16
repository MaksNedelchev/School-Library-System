using System.ComponentModel.DataAnnotations;
using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Models;
using LibraryManagement.Domain.Policies;
using LibraryManagement.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryManagement.Web.Pages.Loans;

public class CreateModel : PageModel
{
    private readonly ILibraryService _libraryService;

    public CreateModel(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    public IReadOnlyList<ReaderListItem> Readers { get; private set; } =
        Array.Empty<ReaderListItem>();

    public IReadOnlyList<AvailableCopyItem> Copies { get; private set; } =
        Array.Empty<AvailableCopyItem>();

    public IReadOnlyList<SelectListItem> ReaderOptions { get; private set; } =
        Array.Empty<SelectListItem>();

    public IReadOnlyList<SelectListItem> CopyOptions { get; private set; } =
        Array.Empty<SelectListItem>();

    public int LoanPeriodDays => LoanPolicy.LoanPeriodDays;

    public int MaxActiveLoans => LoanPolicy.MaxActiveLoansPerReader;

    [BindProperty]
    [Display(Name = "Читател")]
    [Range(1, int.MaxValue, ErrorMessage = "Изберете читател.")]
    public int ReaderId { get; set; }

    [BindProperty]
    [Display(Name = "Екземпляр")]
    [Range(1, int.MaxValue, ErrorMessage = "Изберете свободен екземпляр.")]
    public int BookCopyId { get; set; }

    public async Task<IActionResult> OnGetAsync(
        int? readerId,
        int? copyId,
        CancellationToken cancellationToken)
    {
        await LoadOptionsAsync(cancellationToken);

        ReaderId = readerId ?? 0;
        BookCopyId = copyId ?? 0;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadOptionsAsync(cancellationToken);

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _libraryService.BorrowAsync(
            ReaderId,
            BookCopyId,
            cancellationToken);

        if (!result.IsSuccess)
        {
            ModelState.AddServiceErrors(result.Errors);
            return Page();
        }

        var reader = Readers.FirstOrDefault(item => item.Id == ReaderId);
        var copy = Copies.FirstOrDefault(item => item.Id == BookCopyId);

        TempData["Success"] = copy is null || reader is null
            ? "Заемането е регистрирано."
            : $"„{copy.BookTitle}“ (инв. № {copy.InventoryNumber}) е заета на {reader.FullName}.";

        return RedirectToPage("/Loans/Index");
    }

    private async Task LoadOptionsAsync(CancellationToken cancellationToken)
    {
        Readers = (await _libraryService.GetReadersAsync(cancellationToken))
            .Where(reader => reader.IsActive)
            .ToList();

        Copies = await _libraryService.GetAvailableCopiesAsync(cancellationToken);

        ReaderOptions = Readers
            .Select(reader =>
            {
                var overdue = reader.OverdueLoanCount > 0
                    ? $" · {reader.OverdueLoanCount} просрочено"
                    : string.Empty;

                return new SelectListItem(
                    $"{reader.FullName} · № {reader.SchoolNumber} " +
                    $"({reader.ActiveLoanCount}/{MaxActiveLoans} заемания{overdue})",
                    reader.Id.ToString());
            })
            .ToList();

        CopyOptions = Copies
            .Select(copy => new SelectListItem(
                $"{copy.BookTitle} · инв. № {copy.InventoryNumber}",
                copy.Id.ToString()))
            .ToList();
    }
}
