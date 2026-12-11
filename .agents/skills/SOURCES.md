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
