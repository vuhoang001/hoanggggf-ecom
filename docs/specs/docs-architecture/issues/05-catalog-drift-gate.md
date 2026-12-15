# 05: Catalog-drift gate in docs-check + docs-sync row

**What to build:** Drift between the code and the catalog is caught as a hard CI failure — if an integration event or a service exists in the code but not in the catalog, `docs-check` fails; and the docs-sync rule reminds the maintainer to update the catalog on contract changes.

**Blocked by:** 03, 04

**Status:** ready-for-agent

- [ ] `scripts/docs-check.sh` fails when an integration event in `src/Contracts/IntegrationEvents/Events` is absent from `catalog/`, mirroring the existing `docs/events.md` check (rule #3)
- [ ] Same for a service under `src/Services` that has code but no catalog entry
- [ ] Red-then-green shown: a deliberately removed catalog message makes `docs-check` fail for that exact reason, and restoring it passes
- [ ] `.agents/rules/docs-sync.md` gains a `src/Contracts/**` → "update the matching service/message in `catalog/`" row, stating `docs-auditor` reports `NEEDS-CATALOG-UPDATE` and never edits `catalog/`
- [ ] With ticket 04 complete, `mise run docs-check` passes
- [ ] EventCatalog fitness stays `warning` severity (the hard gate is `docs-check`, not fitness)
