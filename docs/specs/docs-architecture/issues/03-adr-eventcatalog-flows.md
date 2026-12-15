# 03: ADR — EventCatalog Flows as the home of runtime docs

**What to build:** A new accepted ADR records the documentation-architecture decision so it is traceable and enforceable like every other architectural choice: runtime/business flows live in EventCatalog Flows, the catalog is hand-authored and populated incrementally, a CI drift-gate keeps it in sync with the code, and arc42/Docusaurus are deferred.

**Blocked by:** 02

**Status:** done (verified 2026-12-15 — ADR-004 created from template, Compliance Criteria present, `docs-check` green; supersedes nothing so no status change needed)

- [ ] A new `docs/adrs/adr-NNN-<slug>.md` written from `docs/adrs/TEMPLATE.md` with the next free number
- [ ] The `Decision/Why/Rejected/Impact` blockquote is present
- [ ] The Options table names the rejected alternatives (plain `docs/` markdown flows; a separate Docusaurus site; modeling the whole catalog up front)
- [ ] A Compliance Criteria section whose every line is checkable by `grep`, a test or CI — including the catalog-drift rule that ticket 05 implements
- [ ] `mise run docs-check` passes with the new ADR present
- [ ] Any existing ADR it supersedes is marked `Superseded by ADR-NNN` only after user agreement
