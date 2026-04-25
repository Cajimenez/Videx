namespace Videx.Domain.Common;

public class Result<T>
{
    public bool IsSuccess { get; private set; }
    public T? Value { get; private set; }
    public string? Error { get; private set; }
    public IReadOnlyList<string> Errors { get; private set; } = new List<string>();

    private Result() { }

    public static Result<T> Success(T value) => new() { IsSuccess = true, Value = value };
    public static Result<T> Failure(string error) => new() { IsSuccess = false, Error = error, Errors = new[] { error } };
    public static Result<T> Failure(IEnumerable<string> errors)
    {
        var list = errors.ToList();
        return new() { IsSuccess = false, Error = list.FirstOrDefault(), Errors = list };
    }
}

public class Result
{
    public bool IsSuccess { get; private set; }
    public string? Error { get; private set; }
    public IReadOnlyList<string> Errors { get; private set; } = new List<string>();

    private Result() { }

    public static Result Success() => new() { IsSuccess = true };
    public static Result Failure(string error) => new() { IsSuccess = false, Error = error, Errors = new[] { error } };
    public static Result Failure(IEnumerable<string> errors)
    {
        var list = errors.ToList();
        return new() { IsSuccess = false, Error = list.FirstOrDefault(), Errors = list };
    }
}
