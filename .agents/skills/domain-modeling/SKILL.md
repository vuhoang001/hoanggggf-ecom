---
name: domain-modeling
description: Build and sharpen a project's domain model and its GLOSSARY.md. Use when discussing codebase terminology or writing/editing GLOSSARY.md. ADRs are NOT handled here — they follow this repo's own convention.
---

# Domain Modeling

Actively build and sharpen the project's domain model as you design. This is the *active* discipline: challenging terms, inventing edge-case scenarios, and writing the glossary down the moment a term crystallises. (Merely *reading* `GLOSSARY.md` for vocabulary is not this skill: that's a one-line habit any skill can do. This skill is for when you're changing the model, not just consuming it.)

> **ADRs are out of scope for this skill in this repo.** Recording an architecture decision follows the repo's own convention, not any format this skill carries. See `.agents/agents/domain.md`, `docs/adrs/TEMPLATE.md`, and `.agents/rules/new-adr.md`. Do not invent a different ADR directory or a minimalist ADR format; this repo's ADRs live in `docs/adrs/` (plural) with a strict template enforced by `docs-check`, and accepted ADRs are superseded, never deleted.

## File structure

Most repos have a single [bounded context](https://martinfowler.com/bliki/BoundedContext.html), in the DDD sense, with one `GLOSSARY.md` at the root:

```
/
├── GLOSSARY.md        ← this skill maintains this (glossary only)
└── src/
```

If a `GLOSSARY-MAP.md` exists at the root, the repo has multiple contexts and the map points to one `GLOSSARY.md` per context. (This repo is single-context; see `.agents/agents/domain.md`.)

Create `GLOSSARY.md` lazily: only when the first term is resolved.

## During the session

### Challenge against the glossary

When the user uses a term that conflicts with the existing language in `GLOSSARY.md`, call it out immediately. "Your glossary defines 'cancellation' as X, but you seem to mean Y. Which is it?"

### Sharpen fuzzy language

When the user uses vague or overloaded terms, propose a precise canonical term. "You're saying 'account': do you mean the Customer or the User? Those are different things."

### Discuss concrete scenarios

When domain relationships are being discussed, stress-test them with specific scenarios. Invent scenarios that probe edge cases and force the user to be precise about the boundaries between concepts.

### Cross-reference with code

When the user states how something works, check whether the code agrees. If you find a contradiction, surface it: "Your code cancels entire Orders, but you just said partial cancellation is possible. Which is right?"

### Update GLOSSARY.md inline

When a term is resolved, update `GLOSSARY.md` right there. Don't batch these up: capture them as they happen. Use the format in [GLOSSARY-FORMAT.md](./GLOSSARY-FORMAT.md).

`GLOSSARY.md` should be totally devoid of implementation details. Do not treat `GLOSSARY.md` as a spec, a scratch pad, or a repository for implementation decisions. It is a glossary and nothing else.

### When a decision is worth recording

If, while modelling, you hit a decision that is hard to reverse, surprising without context, and the result of a real trade-off, it may deserve an ADR — but author it through the repo convention above (`docs/adrs/TEMPLATE.md` + `.agents/rules/new-adr.md`), not here.
