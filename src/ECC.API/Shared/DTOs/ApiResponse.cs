namespace ECC.Shared.DTOs;

/// <summary>
/// The standard response envelope for all ECC API endpoints.
/// Every controller action returns data wrapped in this envelope:
/// { success: bool, data: T|null, error: { code, message }|null }
///
/// This ensures every API consumer — the React frontend, external modules,
/// and integration tests — can parse responses with a single, consistent pattern.
/// </summary>
/// <typeparam name="T">The type of the response payload.</typeparam>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public ApiErrorDetail? Error { get; set; }

    /// <summary>Creates a successful response with the provided data payload.</summary>
    public static ApiResponse<T> Ok(T data) => new()
    {
        Success = true,
        Data = data,
        Error = null
    };

    /// <summary>Creates a failure response with the provided error code and message.</summary>
    public static ApiResponse<T> Fail(string code, string message) => new()
    {
        Success = false,
        Data = default,
        Error = new ApiErrorDetail { Code = code, Message = message }
    };
}

/// <summary>
/// The error detail block within the standard response envelope.
/// </summary>
public class ApiErrorDetail
{
    /// <summary>The ECC error code (e.g., "IDENTITY_NOT_FOUND", "VALIDATION_FAILED").</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>A human-readable error message safe for display to the end user.</summary>
    public string Message { get; set; } = string.Empty;
}
