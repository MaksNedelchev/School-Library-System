namespace LibraryManagement.Application.Models;

/// <summary>
/// Една грешка от валидацията. <see cref="Field"/> съвпада с името на
/// свойството от входния модел, за да може UI слоят да я покаже до полето.
/// </summary>
public sealed record ValidationError(string Field, string Message);
