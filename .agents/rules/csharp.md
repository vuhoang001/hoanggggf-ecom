---
trigger: glob
globs: "**/*.cs"
---

# C# rules

- Co-locate the endpoint, request, handler and response in `Features/<Feature>/<Slice>`.
- Put DDD aggregates and their supporting domain types in `Domain/AggregatesModel/<Aggregate>`. Keep Domain independent of Infrastructure.
- Use `Mediator.SourceGenerator` for in-process requests. Do not introduce MediatR.
- Map Minimal API routes through `IEndpoint` implementations.
- Seal concrete classes by default.
- Require and propagate `CancellationToken` throughout cancellable call chains, from endpoints and handlers to I/O.
- Map PostgreSQL tables, columns, keys and indexes to `snake_case`, including in migrations.
