namespace LibraryManagement.Application.Models;

/// <summary>
/// Резултат от операция без върната стойност. UI слоят проверява
/// <see cref="IsSuccess"/> и показва <see cref="Errors"/> до съответните полета.
/// </summary>
public sealed record OperationResult(bool IsSuccess, IReadOnlyList<ValidationError> Errors)
{
    public static OperationResult Ok() =>
        new(true, Array.Empty<ValidationError>());

    public static OperationResult Fail(params ValidationError[] errors) =>
        new(false, errors);

    public static OperationResult Fail(IEnumerable<ValidationError> errors) =>
        new(false, errors.ToArray());
}

/// <summary>
/// Резултат от операция, която връща стойност (например ID на нов запис).
/// </summary>
public sealed record OperationResult<T>(
    bool IsSuccess,
    T? Value,
    IReadOnlyList<ValidationError> Errors)
{
    public static OperationResult<T> Ok(T value) =>
        new(true, value, Array.Empty<ValidationError>());

    public static OperationResult<T> Fail(params ValidationError[] errors) =>
        new(false, default, errors);

    public static OperationResult<T> Fail(IEnumerable<ValidationError> errors) =>
        new(false, default, errors.ToArray());
}
