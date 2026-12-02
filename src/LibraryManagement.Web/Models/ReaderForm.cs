using System.ComponentModel.DataAnnotations;
using LibraryManagement.Application.Models;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Web.Models;

/// <summary>Модел на формата за читател.</summary>
public sealed class ReaderForm
{
    [Display(Name = "Училищен номер")]
    [Required(ErrorMessage = "Въведете училищен номер.")]
    [StringLength(30, ErrorMessage = "Училищният номер може да е до 30 символа.")]
    public string SchoolNumber { get; set; } = string.Empty;

    [Display(Name = "Собствено име")]
    [Required(ErrorMessage = "Въведете собствено име.")]
    [StringLength(80, ErrorMessage = "Собственото име може да е до 80 символа.")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Фамилия")]
    [Required(ErrorMessage = "Въведете фамилия.")]
    [StringLength(80, ErrorMessage = "Фамилията може да е до 80 символа.")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Клас")]
    [StringLength(20, ErrorMessage = "Класът може да е до 20 символа.")]
    public string? ClassName { get; set; }

    [Display(Name = "Вид")]
    public ReaderType Type { get; set; } = ReaderType.Student;

    [Display(Name = "Имейл")]
    [EmailAddress(ErrorMessage = "Имейлът не е валиден.")]
    [StringLength(150, ErrorMessage = "Имейлът може да е до 150 символа.")]
    public string? Email { get; set; }

    [Display(Name = "Активен читател")]
    public bool IsActive { get; set; } = true;

    public ReaderInput ToInput() =>
        new(SchoolNumber, FirstName, LastName, ClassName, Type, Email, IsActive);

    public static ReaderForm FromDetails(ReaderDetails reader) =>
        new()
        {
            SchoolNumber = reader.SchoolNumber,
            FirstName = reader.FirstName,
            LastName = reader.LastName,
            ClassName = reader.ClassName,
            Type = reader.Type,
            Email = reader.Email,
            IsActive = reader.IsActive
        };
}
