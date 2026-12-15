# 06: First Flow — book price change propagates to Basket

**What to build:** A browsable EventCatalog Flow documenting real, implemented behaviour: Catalog publishes `BookUpdated`, Basket's handler refreshes the cached price in Redis, and (the synchronous leg) Basket calls Catalog's gRPC `GetBookPrice` when a basket item is set. This is the catalog's first runnable example.

**Blocked by:** 04

**Status:** ready-for-agent

- [ ] A Flow resource exists in `catalog/`, linking the real services and messages modeled in ticket 04
- [ ] The synchronous gRPC `GetBookPrice` leg is shown as a mermaid `sequenceDiagram` in the flow's doc
- [ ] The flow describes implemented behaviour only — cross-checked against the `BookUpdated` handler in Basket and the price client; nothing aspirational
- [ ] `bun run fitness` passes
- [ ] `mise run catalog-build` renders the flow
