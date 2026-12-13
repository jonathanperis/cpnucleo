# Architecture tests

The xUnit suite combines NetArchTest/reflection checks against explicitly referenced production assemblies with Roslyn AST and configuration checks. Missing assemblies must fail rather than silently validating an empty selection.

| Source | Scope |
|---|---|
| `ArchitectureTests.cs` | Forbidden dependencies, `Domain.csproj` isolation, sealed entities, domain repository ports and naming |
| `WebApiEndpointSourceTests.cs` | Endpoint/DTO Roslyn source conventions (`WebApi` and `IdentityApi`) |
| `DapperRepositoryTests.cs` | `DapperRepository<T>` update assignments, navigation exclusion, `ResourceAccess`, and unsortable credentials |
| `DapperRepositorySourceTests.cs` | `ProjectRepository` SQL/sorting invariants, `UnsortableColumns`, and `Send.*EnvelopeAsync` enforcement |
| `FastEndpointsConfigurationTests.cs` | Host, FastEndpoints `9.0.0`, frontend, deployment and workflow contracts |
| `OperationsConfigurationTests.cs` | Inlined production configs vs. source files, per-service environments, container hardening, Dockerfile rules, release supply-chain gates and backup tooling |
| `TenantFoundationTests.cs` | Tenant types/claims as a foundation, not isolated data |
| `FakeDataSeedingTests.cs` | Explicit `Infrastructure.Seeding` / `SeedTool` structure and generation contracts |
| `AstroPagesTests.cs` | Astro-only WebClient and docs pages without client UI frameworks |

Application depends on Domain; Infrastructure references both. Hosts compose use cases and persistence while WebApi and GrpcServer remain independent. Structural checks do not prove business behavior or imply that every endpoint uses Application.

Run from the repository root:

```sh
dotnet test tests/Architecture.Tests/
```

This gate must pass before commits. Runner output supplies test totals. Add rules for material boundaries, load actual target assemblies and make empty selections fail. Pair source checks with observable behavior; avoid assertions tied only to formatting or frozen warning counts.

See the [testing guide](../../docs/wiki/testing.md). Versions live in `Architecture.Tests.csproj`.
