# ADR-004 — EventCatalog Flows as the home of runtime documentation

> **Decision:** Runtime/business flows are documented as EventCatalog Flows in `catalog/`, authored by hand and populated incrementally one flow at a time, with a CI drift-gate keeping the catalog in step with `src/Contracts`.
> **Why:** The repo already scaffolded EventCatalog, the natural home for event-driven docs; one machine-checked home beats scattering flow docs across plain markdown and a second site generator.
> **Rejected:** Plain `docs/` markdown flows, a separate Docusaurus/arc42 site, and auto-generating the catalog from code.
> **Impact:** Flows live in `catalog/` not `docs/`; the catalog is hand-authored and grows per flow; `docs-check` fails on code↔catalog drift; arc42/Docusaurus are deferred; the site deploys to GitHub Pages from its own workflow.

size: long: ADR-004 records the options, consequences and compliance criteria for the documentation architecture — intentionally long.

**Status** — Accepted · **Date** — 2026-12-15

## Context

The repo scaffolded an empty EventCatalog in `catalog/` but had no agreed home, standard, sync check, or deployment for runtime/flow documentation, and a vendored skill had introduced a competing ADR/docs path. Nothing kept documentation in step with the integration events and services defined in `src/Contracts` and `src/Services`. A single, machine-checked home was needed without standing up several competing documentation toolchains.

## Options

| Option | Why rejected |
| --- | --- |
| EventCatalog Flows, hand-authored, drift-gated | Chosen. |
| Plain `docs/` markdown flows | No link to the modeled events/services, no runtime visualization, and drifts from the contracts. |
| Separate Docusaurus/arc42 site | A third toolchain and deploy for content EventCatalog already hosts; heavy for mostly link/shell pages. |
| Auto-generate the catalog from code | No off-the-shelf generator for C# records + proto; building one is a project in itself. |

## Decision & Consequences

- Runtime/business flows are EventCatalog Flows under `catalog/`; synchronous legs (e.g. a gRPC call) use an embedded mermaid `sequenceDiagram`.
- The catalog is authored by hand and populated incrementally, one flow at a time; no code→catalog generator for now.
- `docs-check` fails when an integration event or a service in the code is absent from the catalog; EventCatalog fitness stays advisory (`warning`).
- arc42 and Docusaurus are deferred; a future second doc site is a path under the same GitHub Pages site, never a second repo.
- The catalog deploys to GitHub Pages from a separate, self-gating workflow, loosely coupled from `backend-ci`.

## Compliance Criteria

- `ci`: `scripts/docs-check.sh` fails when an event under `src/Contracts/IntegrationEvents/Events`, or a service under `src/Services` with code, is absent from `catalog/`. Checked by `mise run docs-check`.
- `grep`: no `docs/flows/` directory and no Docusaurus config (`docusaurus.config.*`) exist — flows live only under `catalog/`.
- `grep`: `catalog/eventcatalog.config.js` reads its base path from the `EVENTCATALOG_BASE` environment variable.
- `ci`: a `.github/workflows/docs-pages.yml` builds and deploys the catalog, separate from `backend-ci.yml`.
