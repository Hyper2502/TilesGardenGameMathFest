# C# System Constitution (GEMINI.md)

1. **STACK:** C# 12 / .NET 8 | Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`, `UI/Godot`).
2. **CONTRACT LOCK:** NEVER modify public interfaces in `src/TilesGarden.Application/Interfaces/` without explicit architect approval.
3. **QUERY SECURITY:** NO dynamic string SQL or raw SQL concatenation. Enforce EF Core parameterized LINQ queries exclusively.
4. **CODE STYLE:** Method bodies strictly `< 30` lines. Explicit nullability checks (`#nullable enable`). Follow SOLID principles.
5. **OUTPUT FORMAT:** Return unified git diffs ONLY for code changes. No conversational text or filler.

## Security & Governance Mandates
- Hashing: BCrypt (`BCrypt.Net-Next`) only; zero hardcoded hashes/salts or client-editable hash overrides.
- Errors: Route unhandled errors through `GlobalExceptionMiddleware` / `IGlobalExceptionHandler`; never expose stack traces.
- Dependencies: Every NuGet package requires a `[DEPENDENCY RFC]` in `DEPENDENCY_RFC.md` + `dotnet list package --vulnerable`.
