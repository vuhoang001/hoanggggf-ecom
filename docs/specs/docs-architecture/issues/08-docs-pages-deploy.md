# 08: docs-pages.yml — self-gating GitHub Pages deploy

**What to build:** The EventCatalog site publishes to GitHub Pages from its own workflow, loosely coupled from backend CI. The workflow gates itself on `docs-check` + fitness and deploys only from `main`, so a drifted or broken catalog is never published and the docs pipeline does not wait on backend tests.

**Blocked by:** 05, 07

**Status:** ready-for-agent

- [ ] A new `.github/workflows/docs-pages.yml`, separate from `backend-ci.yml`
- [ ] Triggers on push to `main`, path-filtered to `catalog/**`, `docs/**`, `scripts/docs-check.sh`, and the workflow file itself
- [ ] A build job runs `docs-check` + EventCatalog fitness and builds the site with `EVENTCATALOG_BASE=/hoanggggf-ecom/`; the deploy job `needs` the build job
- [ ] Deploy uses the official Pages actions (`configure-pages` → `upload-pages-artifact` → `deploy-pages`) with `pages: write` + `id-token: write` and the `github-pages` environment; no `gh-pages` branch
- [ ] Pull requests build the site but do not deploy
- [ ] GitHub Pages is enabled with Source = GitHub Actions (one-time, via `gh api` or repo settings)
- [ ] After a merge to `main`, the site is reachable at `https://vuhoang001.github.io/hoanggggf-ecom/`
