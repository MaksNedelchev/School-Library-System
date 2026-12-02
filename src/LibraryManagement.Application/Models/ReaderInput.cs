using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Models;

/// <summary>
/// Данни, въведени от формата за читател. Училищният номер е уникален
/// и се проверява допълнително срещу базата (BR-22).
/// </summary>
public sealed record ReaderInput(
    string SchoolNumber,
    string FirstName,
    string LastName,
    string? ClassName,
    ReaderType Type,
    string? Email,
    bool IsActive);
