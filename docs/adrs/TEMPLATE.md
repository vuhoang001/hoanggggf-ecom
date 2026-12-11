# ADR-NNN — <Decision title>

- **Status** — Proposed | Accepted | Superseded by ADR-NNN
- **Date** — YYYY-MM-DD

## Context

What forces this decision? State the problem, the constraints and the facts. Link the code or ADRs involved. No solution here.

## Decision Drivers

- <Driver, for example a quality attribute, a constraint or a goal from ADR-001>

## Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| <Option A> | <Pros> | <Cons> |
| <Option B> | <Pros> | <Cons> |

## Decision & Consequences

**Decision.** <One or two sentences: what we do, and which option.>

**Consequences.**

- <What gets easier>
- <What gets harder or is now forbidden>
- <Follow-up work, if any>

## Compliance Criteria

Each criterion must be checkable by `grep`, a test or CI. Prefix each with how it is checked. A criterion nobody can check mechanically is a decision driver, not a criterion.

- `grep`: <pattern> must not match under <path>
- `test`: <test or architecture rule that fails when violated>
- `ci`: <CI step or `mise run` task that fails when violated>
