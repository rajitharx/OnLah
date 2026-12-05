namespace OnLah.Domain.Common;

public sealed class Result<T>
{
    private readonly T? _value;

    internal Result(T value)
    {
        _value = value;
        Error = DomainError.None;
        IsSuccess = true;
    }

    internal Result(DomainError error)
    {
        Error = error;
        IsSuccess = false;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    /// <summary>The value of a successful result. Reading it from a failure is a bug, so it throws.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"A failed result has no value. Error: {Error.Code}.");

    public DomainError Error { get; }

    public static implicit operator Result<T>(T value) => new(value);
    public static implicit operator Result<T>(DomainError error) => new(error);
}

public static class Result
{
    public static Result<T> Success<T>(T value) => new(value);
}
