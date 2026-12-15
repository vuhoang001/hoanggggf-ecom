# Vendored skills

Copied unmodified on 2026-12-11. Audited for remote fetch and install lines. Re-audit before updating.

| Skill | Source | License |
| --- | --- | --- |
| run-tests | https://github.com/dotnet/skills/tree/main/plugins/dotnet-test/skills/run-tests | MIT |
| filter-syntax | https://github.com/dotnet/skills/tree/main/plugins/dotnet-test/skills/filter-syntax | MIT |
| optimizing-ef-core-queries | https://github.com/dotnet/skills/tree/main/plugins/dotnet-data/skills/optimizing-ef-core-queries | MIT |
| tunit | https://github.com/managedcode/dotnet-skills/tree/main/catalog/Testing/TUnit/skills/tunit | MIT |
| wolverine | https://github.com/jakenuts/agent-skills/tree/main/skills/wolverine | MIT |

Commands inside these skills that change state, so approve them one by one:
`dotnet new install TUnit.Templates`, `dotnet run -- resources setup`, Playwright `install chromium` sample.
`run-tests` reads `.agents/skill-overlays/dotnet-test/run-tests.md` if present.

## Agent workflow skills (mattpocock/skills)

Copied unmodified on 2026-12-15 from https://github.com/mattpocock/skills at commit `4cf254e`
(the `skills/engineering` and `skills/productivity` groups). License: MIT. Re-audit before updating.
These replace the previous `superpowers` spec→plan→implement workflow: use `to-spec` →
`to-tickets` → `implement`/`implement-spec` task-by-task, with `grill-with-docs`/`grilling`,
`tdd`, `code-review`, `diagnosing-bugs`, and `pr` as the inner-loop skills.

| Skills | Source | License |
| --- | --- | --- |
| ask-matt, code-review, codebase-design, diagnosing-bugs, domain-modeling, grill-with-docs, implement, implement-spec, improve-codebase-architecture, pr, prototype, research, retro, setup-matt-pocock-skills, tdd, to-spec, to-tickets, triage, wayfinder, wizard | https://github.com/mattpocock/skills/tree/main/skills/engineering | MIT |
| grill-me, grilling, handoff, teach, to-questionnaire, wait-what, writing-for-agents | https://github.com/mattpocock/skills/tree/main/skills/productivity | MIT |

Audited for remote fetch and install lines: none found. The only scripts are inert templates the
agent copies before running, not install steps — `wizard/template.sh` and
`diagnosing-bugs/scripts/hitl-loop.template.sh`. `wizard` emits `chmod +x <script>` as part of the
procedure it generates. Skipped the `in-progress`, `deprecated`, and `misc` groups (unstable, or
TypeScript-specific like `migrate-to-shoehorn`). `setup-matt-pocock-skills` is a one-time per-repo
setup helper — run it deliberately, not automatically.

**Local modification:** `domain-modeling` was edited away from "copied unmodified". Its `ADR-FORMAT.md` was deleted and its `SKILL.md` rewritten to cover only the glossary, because this repo keeps a single ADR standard (`docs/adrs/TEMPLATE.md` + `docs-check` + `.agents/rules/new-adr.md`) and the skill's minimalist `docs/adr/` ADR format contradicted it. Re-vendoring this skill must re-apply that cut.
