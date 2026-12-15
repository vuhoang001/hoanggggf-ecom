# 02: Backfill ADR-001/002/003 so docs-check passes

**What to build:** The three existing ADRs conform to the repo template again, so the doc gate is green — with no decision rationale removed, only the required framing added.

**Blocked by:** None (can start immediately)

**Status:** done (verified 2026-12-15 — blockquotes + `size: long:` added to ADR-001/002/003, additive only, `docs-check` 15→0, index regenerated)

- [ ] Each of ADR-001/002/003 gains the four `> **Decision:**` / `> **Why:**` / `> **Rejected:**` / `> **Impact:**` blockquote lines
- [ ] Each gains a `size: long:` override line (they legitimately exceed the 300-word limit)
- [ ] Only additive edits — no existing prose or section is deleted
- [ ] `mise run docs-check` goes from the current 15 violations to 0; show the before and after output
- [ ] If the ADR index is generated, regenerate it (`mise run adr-index`) so `docs/adrs/README.md` reflects the new Decision lines
