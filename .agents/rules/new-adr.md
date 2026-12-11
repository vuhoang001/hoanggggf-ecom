---
trigger: model_decision
description: Use when the user announces a new architecture decision or asks for a new ADR.
---

# New decision → ADR

1. Interview the user on the topic. Ask at most 5 questions, one message. Make each question stand alone, and name your recommended answer.
2. For everything you did not ask, pick the simplest default. List those defaults in the ADR so the user can overrule them.
3. Write the ADR from `docs/adrs/TEMPLATE.md`, in English — ADR-001 is the sole exception, kept in Vietnamese. Use the next free number, `docs/adrs/adr-NNN-<slug>.md`.
4. Every Compliance Criteria item must be checkable by `grep`, a test or CI. If you cannot write one, say so instead of padding.
5. If the decision contradicts an accepted ADR, set that ADR's status to `Superseded by ADR-NNN` only after the user agrees.
6. Run `mise run docs-check` and show the output.
