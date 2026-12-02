#nullable enable

using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Services;
using TilesGarden.Domain.Entities;
using TilesGarden.Infrastructure.ErrorHandling;
using TilesGarden.Infrastructure.Security;
using Xunit;

namespace TilesGarden.Tests.Security;

public sealed class SecurityAndAuthTests
{
    [Fact]
    public void BCryptHasher_ProducesUniqueSaltedHashesAndVerifiesCorrectly()
    {
        BCryptPasswordHasher hasher = new();
        string hash1 = hasher.HashPassword("ClaveDocente#2026");
        string hash2 = hasher.HashPassword("ClaveDocente#2026");

        Assert.NotEqual(hash1, hash2);
        Assert.True(hasher.VerifyPassword("ClaveDocente#2026", hash1));
        Assert.False(hasher.VerifyPassword("ClaveIncorrecta", hash1));
    }

    [Fact]
    public void AdminAuthService_LocksOut_AfterFiveFailedAttempts()
    {
        DateTime fakeNow = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        BCryptPasswordHasher hasher = new();
        string targetHash = hasher.HashPassword("SecretProf!26");
        AdminAuthService auth = new(hasher, targetHash, () => fakeNow);

        for (int i = 0; i < 4; i++)
            Assert.False(auth.Authenticate("wrong").IsLockedOut);

        AuthResult fifth = auth.Authenticate("wrong");
        Assert.False(fifth.Succeeded);
        Assert.True(fifth.IsLockedOut);
        Assert.True(fifth.RemainingLockoutSeconds > 0);
        Assert.False(auth.Authenticate("SecretProf!26").Succeeded);
    }

    [Fact]
    public void GlobalExceptionHandler_UnexpectedError_HidesStackTraceAndInternalMessage()
    {
        GlobalExceptionHandler handler = new();
        InvalidOperationException secretEx = new(@"SQLite path C:\Users\secret\internal.db failed");

        SanitizedErrorResponse response = handler.Handle(secretEx, "TestOp");

        Assert.Equal("INTERNAL_ERROR", response.ErrorCode);
        Assert.DoesNotContain(@"C:\Users", response.PublicMessage);
        Assert.DoesNotContain("SQLite", response.PublicMessage);
        Assert.False(string.IsNullOrWhiteSpace(response.CorrelationId));
    }

    [Fact]
    public void ClassroomPolicy_HasNoAdminHashOverrideProperty()
    {
        Assert.Null(typeof(ClassroomPolicy).GetProperty("LocalAdminHashOverride"));
    }

    [Fact]
    public void ProfileNameSanitizer_StripsBbCodeAndSqlMetacharacters()
    {
        string sanitized = ProfileNameSanitizer.Sanitize("[color=red]Bob'; DROP--[/color]");
        Assert.DoesNotContain("[", sanitized);
        Assert.DoesNotContain("'", sanitized);
        Assert.DoesNotContain(";", sanitized);
        Assert.True(sanitized.Length <= PlayerProfile.MaxNameLength);
    }

    [Fact]
    public async Task AdminEndpoint_WithoutValidSessionToken_ReturnsUnauthorized()
    {
        await using WebApplicationFactory<Program> factory = new();
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync("/api/leaderboard");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("StackTrace", body);
    }
}
