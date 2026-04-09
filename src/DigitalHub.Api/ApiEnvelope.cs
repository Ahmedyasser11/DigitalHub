using System.Text.Json.Serialization;

namespace DigitalHub.Api;

// { "success": true|false, "data"?: T, "error"?: string } — null properties omitted.
public sealed class ApiEnvelope<T>
{
    public bool Success { get; init; }

    // WhenWritingNull is invalid when T is a struct (e.g. Guid); WhenWritingDefault covers null and default(T).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public T? Data { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Error { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, string[]>? Errors { get; init; }

    public static ApiEnvelope<T> Ok(T data) => new() { Success = true, Data = data };

    public static ApiEnvelope<T> Fail(string error) => new() { Success = false, Error = error };
}

public static class Envelope
{
    public static ApiEnvelope<T> Ok<T>(T data) => ApiEnvelope<T>.Ok(data);

    public static ApiEnvelope<object?> OkEmpty() => new() { Success = true };

    public static ApiEnvelope<object?> Fail(string error) => new() { Success = false, Error = error };

    public static ApiEnvelope<object?> ValidationFailed(Dictionary<string, string[]> errors) =>
        new()
        {
            Success = false,
            Error = "One or more validation errors occurred.",
            Errors = errors
        };
}
