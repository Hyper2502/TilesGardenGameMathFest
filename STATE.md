# STATE.md — Tiles Garden (COP2830 Final Capstone)

## Project Identity
- **Solution:** `AlgebraTilesGardenGame.sln`
- **Target Stack:** C# 12 / .NET 8 (`net8.0`), Clean Architecture, EF Core 8 (SQLite Code-First), BCrypt, ASP.NET Core 8 Web API, Godot 4.7 (.NET UI), xUnit.
- **Problem Domain:** Educational quadratic factorization game (`ax² + bx + c = (αx + A)(βx + B)`) with Story progression (50 levels), Endless Arcade leaderboard, and Classroom Teacher Mode.

## Architecture Map
| Project | Layer | Dependencies | Purpose |
| :--- | :--- | :--- | :--- |
| `src/TilesGarden.Domain` | Domain | None | Pure C# entities, value objects, enums, domain exceptions |
| `src/TilesGarden.Application` | Application | Domain | Locked interfaces (`Interfaces/`), GoF Strategy & Factory, Geometry Validation, Use-Case Services |
| `src/TilesGarden.Infrastructure` | Infrastructure | Domain, Application | EF Core 8 SQLite `DbContext`, Parameterized LINQ Repository, BCrypt Hasher, Rate-Limited Admin Auth, Global Exception Handler |
| `src/TilesGarden.Api` | Presentation (HTTP) | Application, Infrastructure | ASP.NET Core 8 Controllers (`Profiles`, `Leaderboard`, `AdminAuth`, `Levels`) + `GlobalExceptionMiddleware` |
| `AlgebraTilesGardenGame` | Presentation (Godot UI) | Domain, Application, Infrastructure | Godot 4.7 scenes, visuals, audio, and thin C# facades delegating to Application/Infrastructure |
| `tests/TilesGarden.Tests` | Verification | Domain, Application, Infrastructure, Api | xUnit domain, GoF pattern, EF Core SQLite LINQ, and Red-Team security regression tests |

## GoF Design Patterns Implemented
1. **Repository Pattern:** `IProfileRepository` -> `SqliteProfileRepository` (EF Core 8 + parameterized LINQ).
2. **Strategy Pattern:** `ILevelGenerationStrategy` -> `StoryLevelGenerationStrategy` & `EndlessLevelGenerationStrategy`, resolved via `LevelStrategyResolver`.
3. **Factory Pattern:** `ITileFactory` -> `AlgebraTileFactory` (creates polarized `±x²`, `±x`, `±1` tiles).

## Locked Interfaces (`src/TilesGarden.Application/Interfaces/`)
- `IProfileRepository`
- `ILevelGenerationStrategy`
- `ITileFactory`
- `IGeometryValidationService`
- `IPasswordHasher`
- `IAdminAuthService`
- `IGlobalExceptionHandler`

## Security Remediation Status
- [x] **SEC-01:** Removed `LocalAdminHashOverride` privilege escalation field from save model and auth flow.
- [x] **SEC-02:** Replaced hardcoded PBKDF2 salt/hash with `BCryptPasswordHasher` (`BCrypt.Net-Next`, work factor 11) + environment variable configuration (`TILES_GARDEN_ADMIN_BCRYPT_HASH`).
- [x] **SEC-03:** Migrated desktop/backend persistence to EF Core 8 Code-First SQLite (`SqliteProfileRepository`) using parameterized LINQ exclusively.
- [x] **SEC-04:** Implemented `GlobalExceptionMiddleware` (API) and `GlobalExceptionHandler` (Core/Godot) returning `SanitizedErrorResponse` with `CorrelationId` (zero stack trace leaks).
- [x] **SEC-05:** Added 5-attempt brute-force lockout (60s cooldown) in `AdminAuthService` + admin token enforcement on privileged API endpoints.
- [x] **SEC-06:** Documented all NuGet packages in `DEPENDENCY_RFC.md` and pinned `SQLitePCLRaw.bundle_e_sqlite3` `2.1.14` (remediating `GHSA-2m69-gcr7-jv3q`) with `0` vulnerabilities verified via `dotnet list package --vulnerable --include-transitive`.
