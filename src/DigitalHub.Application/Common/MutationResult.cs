namespace DigitalHub.Application.Common;

public sealed class MutationResult
{
    public bool Succeeded { get; init; }
    public string? Error { get; init; }
    public FailureKind Kind { get; init; } = FailureKind.BadRequest;

    public static MutationResult Ok() => new() { Succeeded = true };

    public static MutationResult Fail(string error, FailureKind kind = FailureKind.BadRequest) =>
        new() { Succeeded = false, Error = error, Kind = kind };
}

public sealed class MutationResult<T>
{
    public bool Succeeded { get; init; }
    public T? Value { get; init; }
    public string? Error { get; init; }
    public FailureKind Kind { get; init; } = FailureKind.BadRequest;

    public static MutationResult<T> Ok(T value) => new() { Succeeded = true, Value = value };

    public static MutationResult<T> Fail(string error, FailureKind kind = FailureKind.BadRequest) =>
        new() { Succeeded = false, Error = error, Kind = kind };
}
