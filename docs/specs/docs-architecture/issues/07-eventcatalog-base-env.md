# 07: EventCatalog base path from environment

**What to build:** The catalog site builds correctly both locally (served at `/`) and for the GitHub project page (served at `/hoanggggf-ecom/`), driven by an environment variable so neither context breaks the other's asset and link paths.

**Blocked by:** None (can start immediately)

**Status:** in-progress (edit applied — `base` now reads `EVENTCATALOG_BASE ?? '/'`; build verification with/without the env var is PENDING — needs `bun`/`eventcatalog`, not installed in this environment)

- [ ] `catalog/eventcatalog.config.js` sets `base` from `process.env.EVENTCATALOG_BASE ?? '/'`
- [ ] Building with `EVENTCATALOG_BASE=/hoanggggf-ecom/` produces assets and links under `/hoanggggf-ecom/`
- [ ] `mise run catalog-dev` with no env still serves at `/`
- [ ] `mise run catalog-build` succeeds in both cases
