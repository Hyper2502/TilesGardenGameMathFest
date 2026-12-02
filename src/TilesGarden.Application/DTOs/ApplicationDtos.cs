#nullable enable

using TilesGarden.Domain.Enums;

namespace TilesGarden.Application.DTOs;

public sealed record OperationResult<T>(bool Succeeded, T? Value, string ErrorMessage = "")
{
    public static OperationResult<T> Ok(T value) => new(true, value, string.Empty);
    public static OperationResult<T> Fail(string error) => new(false, default, error);
}

public sealed record AuthResult(
    bool Succeeded,
    bool IsLockedOut,
    int RemainingLockoutSeconds,
    string Message,
    string? SessionToken = null);

public sealed record SanitizedErrorResponse(
    string ErrorCode,
    string PublicMessage,
    string CorrelationId);

public sealed record ValidationSummary(
    bool IsValid,
    DomainValidationFailureReason FailureReason,
    string HorizontalFactor,
    string VerticalFactor);
