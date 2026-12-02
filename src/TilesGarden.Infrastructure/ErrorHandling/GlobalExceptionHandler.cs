#nullable enable

using System;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Exceptions;

namespace TilesGarden.Infrastructure.ErrorHandling;

/// <summary>
/// Sanitizes exceptions at application boundaries so stack traces and internal paths never leak (SEC-04).
/// </summary>
public sealed class GlobalExceptionHandler : IGlobalExceptionHandler
{
    private readonly Action<string>? _internalLogger;

    public GlobalExceptionHandler(Action<string>? internalLogger = null)
    {
        _internalLogger = internalLogger;
    }

    public SanitizedErrorResponse Handle(Exception exception, string operationName)
    {
        ArgumentNullException.ThrowIfNull(exception);
        string correlationId = Guid.NewGuid().ToString("N")[..12];
        _internalLogger?.Invoke($"[{correlationId}] {operationName}: {exception.GetType().Name}");

        if (exception is DomainException domainEx)
            return new SanitizedErrorResponse(domainEx.ErrorCode, domainEx.Message, correlationId);

        return new SanitizedErrorResponse(
            "INTERNAL_ERROR",
            "An unexpected error occurred. Reference the correlation ID for support.",
            correlationId);
    }
}
