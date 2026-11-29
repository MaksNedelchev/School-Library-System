namespace LibraryManagement.Application.Models;

/// <summary>
/// Обобщени показатели за началното табло.
/// </summary>
public sealed record DashboardStats(
    int BookTitles,
    int TotalCopies,
    int AvailableCopies,
    int Readers,
    int ActiveLoans,
    int OverdueLoans);
