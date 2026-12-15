# Spec: Documentation architecture overhaul

Status: ready-for-agent

## Problem Statement

The repo's documentation tooling has fragmented and now contradicts itself. The `superpowers` workflow was dropped in favour of vendored `mattpocock/skills`, but that pulled in a `domain-modeling` skill whose ADR format (minimalist, `docs/adr/`, "delete superseded ADRs") directly conflicts with this repo's own ADR system (strict `docs/adrs/TEMPLATE.md`, Compliance Criteria, enforced by `docs-check`, never-delete-accepted). The three existing ADRs predate the template and currently fail `docs-check`. There is no agreed home or standard for documenting runtime/business flows, and the scaffolded EventCatalog site in `catalog/` is empty, unpublished, and has no machine check keeping it in sync with the code. The maintainer wants one coherent documentation architecture — a single ADR standard, a single home for flow docs, machine-enforced sync, and a published site — without standing up three competing doc toolchains.

## Solution

From the maintainer's perspective:

- The repo's own ADR convention (`docs/adrs/` + `TEMPLATE.md` + `.agents/rules/new-adr.md` + `docs-check`) stays the single ADR standard. The competing ADR behaviour of the vendored `domain-modeling` skill is neutralized so no agent writes ADRs the wrong way.
- The three existing ADRs are backfilled so `docs-check` passes again, without losing any of their content.
- Runtime/business flows are documented as **EventCatalog Flows** inside `catalog/`, authored by hand and populated incrementally — one flow at a time — with mermaid `sequenceDiagram` embedded where a synchronous leg needs it. `arc42` and Docusaurus are deferred entirely.
- A new ADR records this documentation-architecture decision so it is traceable like every other architectural choice.
- Code and catalog are kept honest by a hard CI drift-gate: `docs-check` fails when an integration event or service in `src/Contracts` is not modeled in the catalog. The docs-sync rule points contract changes at the catalog and has `docs-auditor` report `NEEDS-CATALOG-UPDATE` (it never edits `catalog/` itself).
- The EventCatalog site is published to GitHub Pages from a separate, loosely-coupled workflow that self-gates (runs `docs-check` + fitness, then deploys on `main`), with the site base path driven by an environment variable so local dev and the deployed project page both work.
- The first concrete, runnable flow documented is "a book price change propagates to Basket" (`BookUpdated` → Basket refreshes its cached price), because it is already implemented and tested.

## User Stories

1. As a maintainer, I want exactly one ADR format in the repo, so that agents stop producing ADRs that fail `docs-check` or break the never-delete rule.
2. As a maintainer, I want the vendored `domain-modeling` skill to stop offering its own ADR format, so that "writing an ADR" always means the repo's template.
3. As a maintainer, I want `domain-modeling` to still help with the glossary, so that I keep the useful half of the skill.
4. As a maintainer, I want `docs-check` to pass on the three existing ADRs, so that CI is green and the gate is trustworthy again.
5. As a maintainer, I want the existing ADRs backfilled rather than rewritten, so that no decision rationale is lost.
6. As a maintainer, I want a single documented home for flows (EventCatalog Flows), so that runtime behaviour is discoverable in one place.
7. As a maintainer, I want flows authored by hand and added incrementally, so that I am not forced to model the whole system or build a code→catalog generator up front.
8. As a maintainer, I want mermaid `sequenceDiagram` available inside a flow, so that synchronous request/response legs (e.g. a gRPC price lookup) are legible.
9. As a maintainer, I want a new ADR recording the documentation-architecture decision, so that future readers know why flows live in EventCatalog and why arc42/Docusaurus were deferred.
10. As a maintainer, I want `docs-check` to fail when `src/Contracts` has an integration event or service the catalog does not model, so that drift is caught as a hard error, not a warning.
11. As a maintainer, I want drift caught on every PR, so that a contributor learns immediately, not at deploy time.
12. As a maintainer, I want `docs-sync` to tell `docs-auditor` to flag `NEEDS-CATALOG-UPDATE` on contract changes, so that the human is reminded even though the agent cannot edit `catalog/`.
13. As a maintainer, I want the EventCatalog site published to GitHub Pages, so that the catalog is browsable without running it locally.
14. As a maintainer, I want the Pages deploy in its own workflow, loosely coupled from `backend-ci`, so that the docs pipeline stands alone and does not wait on backend tests.
15. As a maintainer, I want the deploy to self-gate on `docs-check` + fitness, so that a drifted or broken catalog is never published.
16. As a maintainer, I want deploy to run only on `main` and build-only on PRs, so that unreviewed changes never reach the live site.
17. As a maintainer, I want the site base path set from an environment variable, so that the project Pages URL (`/hoanggggf-ecom/`) works while local dev stays at `/`.
18. As a maintainer, I want a second doc site (Docusaurus) to be hostable later as a path under the same Pages site, so that I never need a second repo.
19. As a maintainer, I want the first flow to document already-implemented behaviour (`BookUpdated` → Basket), so that the catalog reflects reality rather than aspiration.
20. As an agent, I want the repo's doc conventions recorded in `.agents/agents/`, so that I read the right ADR location, tracker, and labels before working.
21. As a maintainer, I want specs and tickets stored as visible in-repo markdown under `docs/specs/`, so that planning is versioned and reviewable, not on GitHub Issues.

## Implementation Decisions

- **Single ADR standard.** `docs/adrs/TEMPLATE.md`, `.agents/rules/new-adr.md`, and `scripts/docs-check.sh` are authoritative. Remove the vendored `domain-modeling` skill's `ADR-FORMAT.md` and edit its `SKILL.md` to cover only the glossary, pointing ADR work at the repo template. Record the removal in `.agents/skills/SOURCES.md`. (The `.agents/agents/domain.md` config already encodes this guardrail.)
- **ADR backfill, not rewrite.** For ADR-001/002/003, add the four `> **Decision/Why/Rejected/Impact:**` blockquote lines the template requires, plus a `size: long:` override line to pass the 300-word limit. Content is added, never cut. Accepted ADRs are never destructively rewritten.
- **New ADR for this decision.** Add the next-numbered ADR recording: EventCatalog Flows as the home of runtime/flow docs; catalog is hand-authored and populated incrementally; a CI drift-gate enforces sync; arc42/Docusaurus are deferred. Its Compliance Criteria must be checkable by `grep`, a test, or CI.
- **Flows home.** Runtime flows are EventCatalog Flows in `catalog/`, not `docs/`-markdown and not Docusaurus. Mermaid `sequenceDiagram` is embedded inside a flow's MDX for synchronous legs.
- **Hand-authored catalog, incremental.** Services and messages are modeled by hand (contracts are C# records + proto, with no off-the-shelf generator); a code→catalog generator is explicitly out of scope. Only the services/messages a flow touches are added, when that flow is written.
- **Drift-gate in `docs-check`.** Extend `scripts/docs-check.sh` so every integration event in `src/Contracts/IntegrationEvents/Events` (and every service under `src/Services`) must appear in `catalog/`, mirroring the existing `docs/events.md` check, and failing CI hard. EventCatalog fitness functions stay advisory (`warning`); the hard gate is `docs-check`.
- **docs-sync entry.** Add a `src/Contracts/**` → "update the matching service/message in `catalog/`" row to `.agents/rules/docs-sync.md`. `docs-auditor` only reports `NEEDS-CATALOG-UPDATE`; it does not edit `catalog/`.
- **Deploy workflow.** A new, separate `.github/workflows/docs-pages.yml`, loosely coupled from `backend-ci.yml`. Triggered on push to `main` filtered to `catalog/**`, `docs/**`, `scripts/docs-check.sh`, and the workflow file. A build job runs `docs-check` + fitness and builds the site; a deploy job `needs` the build job and publishes via the official Pages actions (`configure-pages` → `upload-pages-artifact` → `deploy-pages`) with `pages: write` + `id-token: write` and the `github-pages` environment. No `gh-pages` branch, no auto-generate, no auto-commit. PRs build the site but do not deploy.
- **Base path via env.** `catalog/eventcatalog.config.js` reads `base: process.env.EVENTCATALOG_BASE ?? '/'`; CI sets `EVENTCATALOG_BASE=/hoanggggf-ecom/`, local dev stays `/`.
- **One repo, path-prefixed sites.** Pages serves one site at `vuhoang001.github.io/hoanggggf-ecom/`; a future second site is a path prefix in the same deploy, never a second repo.
- **Drift stays in `backend-ci` too.** The catalog-drift check lives in `docs-check`, which `backend-ci` already runs on PRs, so drift is caught early; `docs-pages` re-runs `docs-check` as its own pre-deploy gate.
- **First flow.** Document `BookUpdated` (published by Catalog) → Basket's handler refreshing its cached price in Redis, including the synchronous gRPC `GetBookPrice` leg used on set-item.
- **Agents are unaffected.** `arch-reviewer` and `docs-auditor` keep their current internals.

## Testing Decisions

- A good test here asserts observable gate behaviour, not implementation detail: the exit code / failure output of `scripts/docs-check.sh`, and EventCatalog fitness output — never the internals of how a check is written.
- **Primary seam: `scripts/docs-check.sh`** (run via `mise run docs-check`). It is the existing machine gate and carries both the ADR-format checks (covering the backfill) and the new catalog-drift check. Test-first: introduce a deliberate drift (an integration event with no catalog entry), confirm `docs-check` goes red for that reason, then make it green by modeling the event. Prior art: the existing check that every event in `src/Contracts/IntegrationEvents/Events` appears in `docs/events.md` (`docs-check` rule #3), and the ADR-001/002 compliance checks already in the script.
- **Secondary seam: EventCatalog fitness** (`catalog/`, run via `bun run fitness`). It verifies the first flow references real, owned services and messages. Prior art: the existing `events-have-producers` and `messages-have-owners` fitness functions.
- These are the only two seams, both pre-existing; no new seam is introduced.

## Out of Scope

- `arc42` documentation and Docusaurus (both deferred entirely).
- Any code→catalog generator; the catalog is hand-authored for now.
- Modeling the whole system in EventCatalog up front (only per-flow, incrementally).
- Raising EventCatalog fitness functions to `error` severity (the hard gate is `docs-check`).
- The Notification OTP / password-reset consumer wiring (tracked separately in `docs/roadmap.md`).
- The exact path scheme for a future second Pages site (decided when that site actually lands).
- Auto-committing generated docs from CI.

## Further Notes

- **Ordered plan** (dependencies in brackets): (a) neutralize `domain-modeling` ADR part + update `SOURCES.md`; (b) backfill ADR-001/002/003 → `docs-check` green; (c) write the new ADR; (d) add catalog-drift gate to `docs-check.sh` + the `docs-sync` row; (e) build the first flow in `catalog/` + the services/messages it touches [needs c, d]; (f) base-path env in `eventcatalog.config.js`; (g) `docs-pages.yml` [needs f]; (h) enable GitHub Pages with Source = GitHub Actions.
- Step (h) is a one-time manual/`gh api` action on repo settings; it cannot be done by a normal code change.
- Do not re-run `/setup-matt-pocock-skills`: it hardcodes `docs/agents/`, which was deliberately consolidated into `.agents/agents/`. Edit `.agents/agents/*.md` directly instead.
- `catalog/dist/` is git-ignored; the Pages workflow builds it fresh in CI.
