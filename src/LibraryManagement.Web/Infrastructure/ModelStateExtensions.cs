using LibraryManagement.Application.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LibraryManagement.Web.Infrastructure;

/// <summary>
/// Пренася грешките от <c>LibraryService</c> в <c>ModelState</c>, за да се покажат
/// до съответното поле с помощта на <c>asp-validation-for</c>.
/// </summary>
public static class ModelStateExtensions
{
    public static void AddServiceErrors(
        this ModelStateDictionary modelState,
        IEnumerable<ValidationError> errors,
        string prefix = "")
    {
        foreach (var error in errors)
        {
            var key = string.IsNullOrEmpty(error.Field)
                ? prefix
                : string.IsNullOrEmpty(prefix)
                    ? error.Field
                    : $"{prefix}.{error.Field}";

            modelState.AddModelError(key, error.Message);
        }
    }
}
