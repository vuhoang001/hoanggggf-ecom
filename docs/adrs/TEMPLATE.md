# ADR-NNN — <Decision title>

> **Decision:** <One sentence: what we do.>
> **Why:** <One sentence: the driving reason.>
> **Rejected:** <One sentence: the main alternative(s) not chosen.>
> **Impact:** <One sentence: what changes because of this.>

**Status** — Proposed | Accepted | Superseded by ADR-NNN · **Date** — YYYY-MM-DD

## Context

<Max 3 sentences: the problem, the constraint, the fact that forces this decision. No solution here.>

## Options

| Option | Why rejected |
| --- | --- |
| <Option A> | Chosen. |
| <Option B> | <Why not.> |

(Max 4 rows. The chosen option's row says "Chosen.")

## Decision & Consequences

- <What we do, expanding the Decision line if needed.>
- <What gets easier.>
- <What gets harder or is now forbidden.>

## Compliance Criteria

Each criterion must be checkable by `grep`, a test or CI. Prefix each with how it is checked. A criterion nobody can check mechanically is a decision driver, not a criterion.

- `grep`: <pattern> must not match under <path>
- `test`: <test or architecture rule that fails when violated>
- `ci`: <CI step or `mise run` task that fails when violated>
