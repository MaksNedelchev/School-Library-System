using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Models;

/// <summary>
/// Данни за един ред в списъка с читатели.
/// </summary>
public sealed record ReaderListItem(
    int Id,
    string SchoolNumber,
    string FullName,
    string? ClassName,
    ReaderType Type,
    int ActiveLoanCount,
    int OverdueLoanCount,
    bool IsActive);
