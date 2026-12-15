# 04: Model Catalog & Basket services + integration events in the catalog

**What to build:** The EventCatalog reflects the current contracts instead of being empty — the Catalog and Basket services and the existing integration events exist as catalog resources, matching `src/Contracts`, so later tickets (the drift-gate and the first flow) have real resources to reference.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] Read the bundled EventCatalog docs under `node_modules/@eventcatalog/core/dist/docs/` first (per `catalog/AGENTS.md`)
- [ ] Catalog and Basket are modeled as EventCatalog services with correct `sends`/`receives`
- [ ] Every integration event under `src/Contracts/IntegrationEvents/Events` (e.g. `BookCreated`, `BookUpdated`) exists as an EventCatalog message with an owner
- [ ] `bun run fitness` in `catalog/` reports no `events-have-producers` or `messages-have-owners` violations
- [ ] `mise run catalog-build` succeeds
