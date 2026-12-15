# hoanggggf-ecom

Book shop MVP: .NET 10 services on Aspire, Wolverine + RabbitMQ, PostgreSQL and Redis.
Source of truth for decisions is `docs/adrs/`. Code and ADR disagree? Ask, do not pick.

## Working style

- Make the smallest change that solves the task. No unrequested refactors or features.
- A change that contradicts an ADR needs a new ADR first. Propose it, do not just code it.
- ADR-001 is written in Vietnamese; every new ADR (ADR-002 onward) is written in English. Keep code, comments and new docs in English.
- Follow every rule in `.agents/rules/`: `docs-sync.md` (always), `csharp.md` (`*.cs`), `context7.md` (library lookups), `new-adr.md` (new decisions), `auth.md` (wiring JWT/auth into a service).

## Quick start

- `mise install` installs the pinned dotnet SDK (10.0.400).
- `mise run restore | build | test | format | docs-check`
- `mise run run` starts the Aspire AppHost. Only when the user asks.
- `mise run catalog-dev | catalog-build` runs the EventCatalog docs site in `catalog/`.

## Project shape

- `src/Services/{Catalog,Basket,Ordering,Rating,Notification,Users}`: one project each. Notification is a worker.
- `src/BuildingBlocks`: shared hosting and messaging setup. `src/Aspire/{AppHost,ServiceDefaults}`: local orchestration.
- `catalog/`: EventCatalog site (bun). Not a service; documents events/commands/services. Read `catalog/AGENTS.md` before editing it.
- `src/Contracts`: wire contracts only — integration events (`IntegrationEvents/Events`) and gRPC contracts (`.proto` under `<service>/v1/`, plus their generated code). No logic.
- `tests/hoanggggf-ecom.<Name>Tests`: TUnit on Microsoft.Testing.Platform. `ArchTests` enforces the rules below.

## Common pitfalls

- Plain `dotnet test <sln>` fails on this runner. Use `mise run test` (`dotnet test --solution`).
- `TreatWarningsAsErrors` is on, and CI runs `dotnet format --verify-no-changes`. Run `mise run format` before finishing.
- Assembly name must equal the project filename, or ArchTests miss the service.
- Service projects must not reference each other. Share through Contracts or BuildingBlocks.
- Basket has no EF Core or PostgreSQL. Redis is its only store.
- Service-to-service calls are gRPC (ADR-002). `.proto` files live only in `src/Contracts/<service>/v1/`. Browser and Next.js use HTTP/JSON.

## Architecture conventions

- C# conventions (slices, aggregates, Mediator, `IEndpoint`, sealing, `CancellationToken`, `snake_case`): `.agents/rules/csharp.md`.
- Events: publish via transactional outbox in the same transaction as the data change. Consumers are idempotent.

## Never do

- Never edit generated gRPC code by hand.
- Never expose an internal gRPC service through the public gateway.
- No MediatR.
- No reading another service's database. Use its HTTP API or its events.
- No package versions in `.csproj`. Versions live only in `Directory.Packages.props`.
- No editing `global.json` unless asked.
- Do not start the Aspire AppHost unless asked.
- Never claim done without running `mise run build` and `mise run test` and showing the output.

## References

- `docs/adrs/adr-001-scope-and-stack.md`: scope, service ownership, messaging, checkout flow.
- `docs/adrs/adr-002-grpc-for-internal-calls.md`: gRPC as the one internal service-to-service protocol, compliance criteria.
- `docs/adrs/adr-003-users-service-and-jwt-auth.md`: `Users` service, JWT ownership/role checks, compliance criteria. See also `.agents/rules/auth.md`.
- `mise.toml`: task definitions. `.github/workflows/backend-ci.yml`: CI gates.
- `tests/hoanggggf-ecom.ArchTests/ServiceArchitectureTests.cs`: enforced architecture rules.

## Agent skills

- **Issue tracker** — local markdown under `docs/specs/`, committed to the repo. See `.agents/agents/issue-tracker.md`.
- **Triage labels** — five canonical labels (`triage` skill installed). See `.agents/agents/triage-labels.md`.
- **Domain docs** — single-context; ADRs stay in `docs/adrs/` with the repo template. See `.agents/agents/domain.md`.
