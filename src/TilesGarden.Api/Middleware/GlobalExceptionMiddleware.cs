#nullable enable

using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Exceptions;

namespace TilesGarden.Api.Middleware;

/// <summary>
/// Global Exception Middleware hiding stack traces and framework internals from HTTP responses.
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IGlobalExceptionHandler _handler;

    public GlobalExceptionMiddleware(RequestDelegate next, IGlobalExceptionHandler handler)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _handler = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await WriteSanitizedResponseAsync(context, ex);
        }
    }

    private async Task WriteSanitizedResponseAsync(HttpContext context, Exception ex)
    {
        SanitizedErrorResponse payload = _handler.Handle(ex, context.Request.Path.Value ?? "HTTP");
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = MapStatusCode(ex);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }

    private static int MapStatusCode(Exception ex) => ex switch
    {
        UnauthorizedDomainAccessException => (int)HttpStatusCode.Unauthorized,
        EntityNotFoundDomainException => (int)HttpStatusCode.NotFound,
        DomainValidationException => (int)HttpStatusCode.BadRequest,
        ProfilePolicyViolationException => (int)HttpStatusCode.Forbidden,
        _ => (int)HttpStatusCode.InternalServerError
    };
}
