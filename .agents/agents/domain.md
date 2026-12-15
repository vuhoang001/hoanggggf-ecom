# Domain Docs

How the engineering skills should consume this repo's domain documentation when exploring the codebase.

This repo is **single-context**.

## Before exploring, read these

- **`GLOSSARY.md`** at the repo root, if it exists. It is created lazily by `/domain-modeling` when the first domain term is resolved; it is absent today.
- **`docs/adrs/`**: read the ADRs that touch the area you're about to work in. Note the plural `adrs/` — this repo's ADRs live there, **not** in `docs/adr/`.

If a file doesn't exist, **proceed silently**. Don't flag its absence; don't suggest creating it upfront.

## ADRs: this repo's format is authoritative

ADRs here follow the repo's own convention, **not** the minimalist mattpocock `domain-modeling` ADR format:

- Location and name: `docs/adrs/adr-NNN-<slug>.md`.
- Template: `docs/adrs/TEMPLATE.md` — a `Decision/Why/Rejected/Impact` blockquote, `Context`, an `Options` table, `Decision & Consequences`, and a **`Compliance Criteria`** section whose every line is checkable by `grep`, a test or CI.
- Workflow for a new decision: `.agents/rules/new-adr.md`.
- Enforced by `mise run docs-check` (`scripts/docs-check.sh`) and reviewed by the `arch-reviewer` agent.
- **Never** rewrite or delete an accepted ADR; supersede it with a new one (`Superseded by ADR-NNN`). This overrides any skill guidance that says to delete superseded ADRs.

`/domain-modeling` may still maintain `GLOSSARY.md` (glossary only), but any ADR it proposes must use the template above.

## Use the glossary's vocabulary

When your output names a domain concept (an issue title, a refactor proposal, a hypothesis, a test name), use the term as defined in `GLOSSARY.md`. Don't drift to synonyms the glossary explicitly avoids.

If the concept you need isn't in the glossary yet, that's a signal: either you're inventing language the project doesn't use (reconsider) or there's a real gap (note it for `/domain-modeling`).

## Flag ADR conflicts

If your output contradicts an existing ADR, surface it explicitly rather than silently overriding:

> _Contradicts ADR-002 (gRPC for internal calls), but worth reopening because…_
