# 01: Neutralize the vendored domain-modeling ADR format

**What to build:** The vendored `domain-modeling` skill stops competing with this repo's ADR convention. It keeps only its glossary role, and any ADR guidance it gives points at the repo's template. The provenance note records that the ADR portion was cut on purpose.

**Blocked by:** None (can start immediately)

**Status:** done (verified 2026-12-15 — `ADR-FORMAT.md` removed, `SKILL.md` glossary-only, `grep docs/adr/` clean, `SOURCES.md` noted, `docs-check` green)

- [ ] `.agents/skills/domain-modeling/ADR-FORMAT.md` is removed
- [ ] `.agents/skills/domain-modeling/SKILL.md` no longer describes an ADR format or a `docs/adr/` directory; it covers the glossary and points ADR work at `docs/adrs/TEMPLATE.md` and `.agents/rules/new-adr.md`
- [ ] `grep -ri "docs/adr/" .agents/skills/domain-modeling` finds nothing (no singular-dir convention left)
- [ ] `.agents/skills/SOURCES.md` records that the ADR portion of this skill was intentionally removed
- [ ] `mise run docs-check` shows no new failures caused by this change
