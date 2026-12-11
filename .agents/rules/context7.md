---
trigger: model_decision
description: Use before writing code that calls a library API whose behavior depends on its version.
---

# Context7

Look up library docs with Context7 before you use a version-sensitive API. Do not rely on memory.

- Applies to packages pinned in `Directory.Packages.props` and to .NET 10 / Aspire APIs (Wolverine, Mediator.SourceGenerator, EF Core, TUnit, ArchUnitNET, Pact).
- Resolve the library, then query for the specific API or behavior. Match the version in `Directory.Packages.props`.
- Maximum 3 Context7 calls per user question. If 3 calls do not settle it, say what is unconfirmed.
- Cite the source: library name, version and doc page or snippet you used.
- Skip the lookup for stable language and BCL basics.
