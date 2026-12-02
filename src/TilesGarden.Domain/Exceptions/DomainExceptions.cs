#nullable enable

using System;

namespace TilesGarden.Domain.Exceptions;

/// <summary>Base exception for business rule violations in the Tiles Garden domain.</summary>
public abstract class DomainException : Exception
{
    public string ErrorCode { get; }

    protected DomainException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}

public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string message)
        : base("DOMAIN_VALIDATION_ERROR", message)
    {
    }
}

public sealed class ProfilePolicyViolationException : DomainException
{
    public ProfilePolicyViolationException(string message)
        : base("PROFILE_POLICY_VIOLATION", message)
    {
    }
}

public sealed class UnauthorizedDomainAccessException : DomainException
{
    public UnauthorizedDomainAccessException(string message)
        : base("UNAUTHORIZED_ACCESS", message)
    {
    }
}

public sealed class EntityNotFoundDomainException : DomainException
{
    public EntityNotFoundDomainException(string entityName, string key)
        : base("ENTITY_NOT_FOUND", $"{entityName} '{key}' was not found.")
    {
    }
}
