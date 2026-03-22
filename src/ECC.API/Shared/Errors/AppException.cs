namespace ECC.Shared.Errors;

/// <summary>
/// The single exception type used across all ECC service and repository layers.
/// Every error in ECC flows through AppException with a structured error code
/// that the controller layer maps to the appropriate HTTP status code.
///
/// Error Code Reference:
///   IDENTITY_NOT_FOUND    → HTTP 404 — Entra Object ID not in Security_User
///   INSUFFICIENT_AUTHORITY → HTTP 403 — User lacks required permission flags
///   VALIDATION_FAILED      → HTTP 400 — DTO validation or business rule failure
///   ROLE_ALREADY_ACTIVE    → HTTP 409 — Duplicate active role assignment
///   DATABASE_ERROR         → HTTP 500 — SqlException from repository layer
///   AUTH_ERROR             → HTTP 401 — Token or identity extraction failure
/// </summary>
public class AppException : Exception
{
    /// <summary>
    /// The structured error code that identifies this failure category.
    /// Maps to HTTP status codes in the controller exception handling middleware.
    /// </summary>
    public string ErrorCode { get; }

    /// <summary>
    /// Creates a new AppException with the specified error code and message.
    /// </summary>
    /// <param name="errorCode">The ECC error code (e.g., "IDENTITY_NOT_FOUND").</param>
    /// <param name="message">A human-readable description of the error.</param>
    /// <param name="innerException">The original exception, if wrapping a caught exception.</param>
    public AppException(string errorCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
