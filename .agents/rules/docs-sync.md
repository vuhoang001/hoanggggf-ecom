---
trigger: always_on
---

# Docs sync

After you change behavior, contracts or architecture, check the docs before you finish.

1. Look up each changed path in the table. Read the mapped doc.
2. Update every doc that is now wrong or incomplete.
3. Report which docs you changed, or state that none needed changes.

| Changed path | Check |
| --- | --- |
| `src/Services/**` (new service, ownership, data store, checkout flow) | `docs/adrs/adr-001-scope-and-stack.md` |
| `src/Contracts/**/*.proto`, `buf.yaml`, gRPC servers and clients | `docs/adrs/adr-002-grpc-for-internal-calls.md`. It supersedes ADR-001's sync-protocol section and its gRPC exception. |
| `src/BuildingBlocks/**`, messaging setup | `docs/adrs/adr-001-scope-and-stack.md`: "Dịch vụ và quyền sở hữu dữ liệu" |
| `**/Features/**` HTTP endpoints (browser-facing) | `docs/adrs/adr-001-scope-and-stack.md`: "Checkout không dùng saga" |
| `src/Aspire/**` | `docs/adrs/adr-001-scope-and-stack.md`; `AGENTS.md` (Quick start) |
| `mise.toml`, `.github/workflows/**`, `global.json` | `AGENTS.md` (Quick start, Common pitfalls) |
| `tests/**/ServiceArchitectureTests.cs`, `Directory.Build.props` | `AGENTS.md` (Common pitfalls, Architecture conventions), `.agents/rules/csharp.md` |
| `src/Contracts/IntegrationEvents/Events/**` | `docs/events.md`: every event type must appear there |
| Any decision that contradicts an ADR | Add a new ADR in `docs/adrs/`. Do not silently edit an accepted one. Every ADR except TEMPLATE needs a "Compliance Criteria" section. |

Only `docs/adrs/` exists today. If a change needs a doc location that does not exist, say so. Do not invent a docs tree.
