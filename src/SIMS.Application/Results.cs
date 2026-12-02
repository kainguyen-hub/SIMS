namespace SIMS.Application;

public sealed record Error(string Code, string Message);

public sealed class Result
{
    private Result(bool succeeded, Error? error) { Succeeded = succeeded; Error = error; }
    public bool Succeeded { get; }
    public Error? Error { get; }
    public static Result Success() => new(true, null);
    public static Result Failure(string code, string message) => new(false, new Error(code, message));
}

public sealed class Result<T>
{
    private Result(T? value, Error? error) { Value = value; Error = error; Succeeded = error is null; }
    public bool Succeeded { get; }
    public T? Value { get; }
    public Error? Error { get; }
    public static Result<T> Success(T value) => new(value, null);
    public static Result<T> Failure(string code, string message) => new(default, new Error(code, message));
}
