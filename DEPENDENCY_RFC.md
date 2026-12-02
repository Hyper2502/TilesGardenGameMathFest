# DEPENDENCY_RFC.md — Third-Party NuGet Governance Protocol

Per COP2830 Section 5.0, every third-party NuGet package requires a documented `[DEPENDENCY RFC]`, CVE review on NuGet.org, and verification via `dotnet list package --vulnerable`.

---

## [DEPENDENCY RFC-001] Microsoft.EntityFrameworkCore.Sqlite
- **Package:** `Microsoft.EntityFrameworkCore.Sqlite` (`8.0.11`)
- **Target Project:** `src/TilesGarden.Infrastructure/TilesGarden.Infrastructure.csproj`
- **Purpose:** Code-First ORM persistence and strictly parameterized LINQ queries against SQLite (`tiles_garden.db`), replacing raw JSON file persistence.
- **Security Rationale:** Eliminates SQL injection via compiler-checked parameterized queries and prevents manual JSON privilege tampering.
- **Approval:** Approved by Lead Architect.

## [DEPENDENCY RFC-002] Microsoft.EntityFrameworkCore.Design
- **Package:** `Microsoft.EntityFrameworkCore.Design` (`8.0.11`, `PrivateAssets="all"`)
- **Target Project:** `src/TilesGarden.Infrastructure/TilesGarden.Infrastructure.csproj`, `src/TilesGarden.Api/TilesGarden.Api.csproj`
- **Purpose:** Design-time Code-First migration tooling (`dotnet ef migrations add`). Not bundled into runtime output.
- **Approval:** Approved by Lead Architect.

## [DEPENDENCY RFC-003] BCrypt.Net-Next
- **Package:** `BCrypt.Net-Next` (`4.0.3`)
- **Target Project:** `src/TilesGarden.Infrastructure/TilesGarden.Infrastructure.csproj`
- **Purpose:** Adaptive password hashing (work factor 11, per-hash cryptographic random salt) for Teacher/Admin Mode authentication.
- **Security Rationale:** Replaces static hardcoded salt/hash and satisfies COP2830 Section 4.0 cryptographic requirements.
- **Approval:** Approved by Lead Architect.

## [DEPENDENCY RFC-004] xUnit & Test Host Packages
- **Packages:**
  - `Microsoft.NET.Test.Sdk` (`17.11.1`)
  - `xunit` (`2.9.2`)
  - `xunit.runner.visualstudio` (`2.8.2`, `PrivateAssets="all"`)
  - `Microsoft.AspNetCore.Mvc.Testing` (`8.0.11`)
- **Target Project:** `tests/TilesGarden.Tests/TilesGarden.Tests.csproj`
- **Purpose:** Automated unit, integration, repository, and Red-Team security testing (including HTTP middleware verification).
- **Approval:** Approved by Lead Architect.

## [DEPENDENCY RFC-005] SQLitePCLRaw.bundle_e_sqlite3 (Security Pin)
- **Package:** `SQLitePCLRaw.bundle_e_sqlite3` (`2.1.14`)
- **Target Project:** `src/TilesGarden.Infrastructure/TilesGarden.Infrastructure.csproj`
- **Purpose:** Direct version pin overriding vulnerable transitive dependency `SQLitePCLRaw.lib.e_sqlite3` (`2.1.6`) pulled by `Microsoft.EntityFrameworkCore.Sqlite` (`8.0.11`).
- **Security Rationale:** Remediates High-severity advisory `GHSA-2m69-gcr7-jv3q` detected during `dotnet list package --vulnerable --include-transitive` (updated from `2.1.11` to `2.1.14` per contingency rule to achieve 0 vulnerabilities).
- **Approval:** Approved by Lead Architect.

---

## Mandatory Local Vulnerability Audit Evidence
Execute from repository root after installing files and paste the terminal output below:

```bash
dotnet restore AlgebraTilesGardenGame.sln
dotnet list AlgebraTilesGardenGame.sln package --vulnerable --include-transitive
```

```text
Se han usado los orígenes siguientes:
   https://api.nuget.org/v3/index.json

El proyecto "AlgebraTilesGardenGame" especificado no tiene paquetes vulnerables en los orígenes actuales.
El proyecto "TilesGarden.Domain" especificado no tiene paquetes vulnerables en los orígenes actuales.
El proyecto "TilesGarden.Application" especificado no tiene paquetes vulnerables en los orígenes actuales.
El proyecto "TilesGarden.Infrastructure" especificado no tiene paquetes vulnerables en los orígenes actuales.
El proyecto "TilesGarden.Api" especificado no tiene paquetes vulnerables en los orígenes actuales.
El proyecto "TilesGarden.Tests" especificado no tiene paquetes vulnerables en los orígenes actuales.
```
