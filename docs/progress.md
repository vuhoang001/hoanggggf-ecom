# Progress

Status is tracked per phase of `docs/roadmap.md`. An item is checked only with command output as evidence, not an agent's claim.

## Phase 0 — Fix the foundation

- [x] `mise install` — pinned dotnet 10.0.400 and buf 1.66.1 resolved via `mise ls dotnet` / `which buf`.
- [x] `mise run build` — 0 warnings, 0 errors. Fixed before this log existed: Basket/Catalog referenced invented gRPC type names (`BookPrices`, `GetPriceRequest`, `GetPriceReply`) that do not match the generated code (`BookPriceService`, `GetBookPriceRequest`, `GetBookPriceResponse`); `Basket/Program.cs` and `Catalog/Program.cs` called `options.DisableConventionalDiscovery()` instead of `options.Discovery.DisableConventionalDiscovery()`; `ArchTests` had an `Assembly` ambiguity against TUnit's global `using static HookType` and called `ResideInNamespace(pattern, true)`, which this ArchUnitNET version does not expose (the regex overload is `ResideInNamespaceMatching`).
- [x] `mise run test` — 5/5 passed (`ArchTests`, `BasketTests`, `CatalogTests`).
- [x] `mise run docs-check` — OK. Required adding `Microsoft.Extensions.Http.Resilience` (verified on nuget.org, `lib/net10.0/` confirmed present in the 10.11.1 package) to `Directory.Packages.props`, referencing it from `Basket.csproj`, and chaining `.AddStandardResilienceHandler()` onto the `AddGrpcClient<BookPriceService.BookPriceServiceClient>()` call per ADR-002.
- [x] `git init -b main`, first commit `f2298c2`. No separate "red" commit exists: the proto-name/Wolverine/ArchTests/resilience fixes above were already applied to the working tree before `git init` ran in this session, so the first commit is already green.
- [x] Removed the stale "Only `docs/adrs/` exists today" line from `.agents/rules/docs-sync.md` now that `docs/architecture.md` and this file exist; made ADR language consistent (ADR-001 Vietnamese, ADR-002 onward English) across `AGENTS.md` and `.agents/rules/new-adr.md`; corrected `.agents/agents/arch-reviewer.md`'s "Never do" check so it matches `AGENTS.md` (hand-edited generated gRPC code, gateway exposure) instead of banning gRPC/`.proto` outright, which contradicted ADR-002.
- [ ] Hook test (`git push --force` must be blocked) — needs a fresh session; not run from this one.

## Phase 1 — Decisions and rules

- [x] `docs/architecture.md` added (one page, one Mermaid diagram of the five services and who owns which store).
- [ ] `docs/glossary.md` — not started.
- [ ] Remaining ADRs (slice layout, `Mediator.SourceGenerator`, Vogen, `snake_case`, migrations vs `EnsureCreated`, RabbitMQ+outbox, shared Contracts) — not started.
