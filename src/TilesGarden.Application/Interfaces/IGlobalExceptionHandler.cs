#nullable enable

using System;
using TilesGarden.Application.DTOs;

namespace TilesGarden.Application.Interfaces;

/// <summary>Global exception boundary returning sanitized error payloads without stack traces.</summary>
public interface IGlobalExceptionHandler
{
    SanitizedErrorResponse Handle(Exception exception, string operationName);
}
