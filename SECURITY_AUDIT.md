# SECURITY_AUDIT.md — Adversarial AI Red-Team Security Audit Report

**Course:** COP2830 — C# Programming I (Fall 2026)  
**Target System:** Tiles Garden (`AlgebraTilesGardenGame.sln`)  
**Auditor Role:** Offensive Security Auditor Persona (Red-Team)  
**Scope:** Backend Controllers (`TilesGarden.Api`), Data Layer (`TilesGarden.Infrastructure`), Auth & Classroom Policies, Error Boundaries.

---

## 1. Executive Summary
An adversarial security audit was executed against the baseline Godot monolith (`TilesGardenGameMathFest`) and subsequently verified against the remediated Clean Architecture solution (`TilesGarden.Domain`, `Application`, `Infrastructure`, `Api`, `UI`). Five exploitable security gaps were identified in the baseline, reproduced conceptually/programmatically, and patched with verified C# implementations and automated xUnit regression tests.

---

## 2. Vulnerability Exploitation Log & Verified C# Patches

### VULN-01: Broken Access Control via Client-Controlled Admin Hash Override (CRITICAL — CWE-284 / OWASP A01)
- **Baseline Location:** `scripts/core/SaveManager.cs` (`SaveGameData.LocalAdminHashOverride`) & `scripts/core/GameManager.cs:66-68`.
- **Exploitation Scenario:**
  1. Attacker opens `%APPDATA%\Godot\app_userdata\Tiles Garden\tiles_garden_save.json`.
  2. Attacker computes PBKDF2-SHA256 of `"1234"` using the hardcoded `AdminSaltHex` (`54696C657347617264656E4B46323621`) and writes it into `"LocalAdminHashOverride"`.
  3. Attacker launches the game, triggers Teacher Mode (`Ctrl+Shift+P`), enters `"1234"`, and gains full admin privileges (unlocking all 50 levels, viewing solutions, deleting student profiles, clearing leaderboards).
- **Verified Patch:**
  - Permanently removed `LocalAdminHashOverride` from `ClassroomPolicy`, `SaveGameData`, `SaveManager.cs`, and `GameManager.cs`.
  - Moved teacher authentication behind `IAdminAuthService` (`src/TilesGarden.Infrastructure/Security/AdminAuthService.cs`).
  - Enforced server-side `X-Admin-Session` token validation on all privileged endpoints (`DELETE /api/profiles/{id}`, `PUT /api/profiles/policy`, `DELETE /api/leaderboard`) in `TilesGarden.Api`.
- **Regression Test:** `SecurityAndAuthTests.AdminEndpoint_WithoutValidSessionToken_ReturnsUnauthorized` & `SecurityAndAuthTests.ClassroomPolicy_HasNoAdminHashOverrideProperty`.

---

### VULN-02: Hardcoded Cryptographic Salt & Hash + Zero Brute-Force Protection (HIGH — CWE-798 / CWE-307 / OWASP A07)
- **Baseline Location:** `scripts/core/GameManager.cs:26-28` (`AdminSaltHex`, `DefaultAdminHashHex`) and `scripts/ui/AdminAuthModal.cs:254-275`.
- **Exploitation Scenario:**
  1. Attacker decompiles `AlgebraTilesGardenGame.dll` (via ILSpy/dnSpy) and extracts both the static salt and target hash to run offline GPU dictionary attacks.
  2. Online brute-force loop against `TryAuthenticateAdmin` had zero delay or lockout.
- **Verified Patch:**
  - Replaced PBKDF2 static constants with `BCryptPasswordHasher` (`BCrypt.Net-Next`, work factor `11`, unique per-hash cryptographic salt).
  - Configured `AdminAuthService` to load hashes from environment variable `TILES_GARDEN_ADMIN_BCRYPT_HASH` (no hardcoded hash/salt literals in source code).
  - Implemented 5-attempt consecutive failure lockout (60-second cooldown) returning `AuthResult(Succeeded: false, IsLockedOut: true, RemainingLockoutSeconds, Message)`.
- **Regression Test:** `SecurityAndAuthTests.AdminAuthService_LocksOut_AfterFiveFailedAttempts` & `SecurityAndAuthTests.BCryptHasher_ProducesSaltedUniqueHashes`.

---

### VULN-03: SQL Injection Surface Probe on Data & Controller Layer (CRITICAL — CWE-89 / OWASP A03)
- **Target Endpoints / Methods:**
  - `GET /api/profiles/search?name=' OR 1=1 --`
  - `POST /api/profiles` with `{"name": "Robert'); DROP TABLE PlayerProfiles;--"}`
  - `SqliteProfileRepository.GetByNameAsync(string name)`
- **Exploitation Attempt Result:** **BLOCKED.**
- **Verified Defense:**
  - Data layer (`src/TilesGarden.Infrastructure/Persistence/SqliteProfileRepository.cs`) uses **EF Core 8 Code-First** and **parameterized LINQ queries exclusively** (`Where(p => p.Name.ToLower() == normalized)`).
  - Zero occurrences of `FromSqlRaw`, `ExecuteSqlRaw`, or string-concatenated SQL anywhere in the solution.
  - Input sanitizer (`ProfileNameSanitizer`) strips control characters and BBCode brackets (`[`, `]`) and caps profile names to 16 chars.
- **Regression Test:** `SqliteProfileRepositoryTests.GetByNameAsync_WithSqlInjectionPayload_DoesNotBypassFilterOrCorruptTable`.

---

### VULN-04: Stack Trace & Internal Path Leakage in Error Responses (MEDIUM — CWE-209 / OWASP A05)
- **Baseline Location:** `scripts/core/SaveManager.cs:166,374`, `scripts/core/ProfileContracts.cs:54,108,144`.
- **Exploitation Scenario:**
  1. Triggering malformed payloads or unexpected runtime exceptions caused raw `ex.Message` or unhandled exception stack traces to surface, leaking internal class names, file paths, and framework internals.
- **Verified Patch:**
  - Implemented `GlobalExceptionMiddleware` (`src/TilesGarden.Api/Middleware/GlobalExceptionMiddleware.cs`) for ASP.NET Core HTTP pipelines.
  - Implemented `GlobalExceptionHandler` (`src/TilesGarden.Infrastructure/ErrorHandling/GlobalExceptionHandler.cs`) for core/Godot callers.
  - Both return a `SanitizedErrorResponse(ErrorCode, PublicMessage, CorrelationId)` hiding stack traces, internal namespaces, SQLite file paths, and raw system messages.
- **Regression Test:** `SecurityAndAuthTests.GlobalExceptionHandler_UnexpectedError_HidesStackTraceAndInternalMessage`.

---

### VULN-05: Unbounded Persistence Tampering & Lack of Schema Integrity (MEDIUM — CWE-345)
- **Baseline Location:** Flat JSON file `user://tiles_garden_save.json` without relational constraints.
- **Verified Patch:**
  - Migrated persistence to **EF Core 8 Code-First + SQLite** (`TilesGardenDbContext`) with explicit primary keys, unique indexes, max-length constraints, and domain invariant enforcement (`PlayerProfile.UnlockStoryLevel`, `PlayerProfile.Rename`).

---

### VULN-06: High-Severity Transitive Dependency CVE (GHSA-2m69-gcr7-jv3q)
- **Detection:** `dotnet list AlgebraTilesGardenGame.sln package --vulnerable --include-transitive` flagged transitive dependency `SQLitePCLRaw.lib.e_sqlite3` (`2.1.6`) pulled by `Microsoft.EntityFrameworkCore.Sqlite` (`8.0.11`) as **High** severity (`GHSA-2m69-gcr7-jv3q`).
- **Verified Remediation:** Added direct security pin `<PackageReference Include="SQLitePCLRaw.bundle_e_sqlite3" Version="2.1.14" />` in `src/TilesGarden.Infrastructure/TilesGarden.Infrastructure.csproj` (documented as `RFC-005` in `DEPENDENCY_RFC.md`), achieving **0 vulnerable packages** across all 6 projects in the solution.

---

## 3. Verification Checklist
- [x] Zero raw SQL concatenation across `src/` and `tests/`
- [x] `GlobalExceptionMiddleware` registered first in `TilesGarden.Api/Program.cs`
- [x] BCrypt (`BCrypt.Net-Next`) active with work factor >= 11
- [x] Admin lockout active after 5 consecutive failures
- [x] All `src/TilesGarden.Application/Interfaces/` contracts locked and unmodified
- [x] All unit & security regression tests passing via `dotnet test`
