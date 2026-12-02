namespace LibraryManagement.Application.Validation;

/// <summary>Помощни методи за нормализиране на текстови входове.</summary>
internal static class TextInput
{
    public static string Clean(string? value) => value?.Trim() ?? string.Empty;

    public static string? CleanOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
