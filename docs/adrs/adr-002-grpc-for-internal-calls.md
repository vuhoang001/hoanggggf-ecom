# ADR-002 — gRPC for internal service-to-service calls

> **Decision:** All synchronous service-to-service calls use gRPC unary RPCs; browser and Next.js stay on HTTP/JSON; asynchronous integration events stay on RabbitMQ via Wolverine.
> **Why:** One protocol with contracts generated from a single `.proto` schema, checked mechanically in CI, with native deadline and cancellation propagation, so clients and servers cannot drift.
> **Rejected:** Hand-maintained HTTP/JSON + OpenAPI (drifts, no deadline propagation); and the status quo of gRPC for the price query only (keeps two protocols and two contract styles).
> **Impact:** `.proto` lives only in `src/Contracts`, generated code is never committed, every gRPC client must add resilience, and the planned `/internal/v1` HTTP endpoints are dropped.

size: long: ADR-002 records the gRPC contract defaults, the Pact/plugin specifics and the compliance criteria — intentionally long.

- **Status** — Accepted. Supersedes in part [ADR-001](adr-001-scope-and-stack.md): the section "HTTP/JSON là giao thức đồng bộ mặc định của MVP" and its subsection "Ngoại lệ gRPC cho truy vấn giá của Basket". The rest of ADR-001 stands.
- **Date** — 2026-12-11

## Context

ADR-001 made HTTP/JSON the default for synchronous calls, with one gRPC exception: Basket asks Catalog for a book price (`catalog.v1.BookPrices/GetPrice`, already built). Ordering's calls to Basket and Catalog (`IBasketClient`, `ICatalogClient`) are not built yet and were planned as HTTP/JSON under `/internal/v1`, guarded by Pact HTTP contracts.

That leaves two protocols for internal calls, two ways to guard contracts, and a hand-maintained HTTP contract next to a generated gRPC one. Next.js and the browser call the backend over HTTP/JSON, and that does not change.

## Decision Drivers

- One protocol for every synchronous service-to-service call.
- Contracts generated from one schema, so clients and servers cannot drift.
- Schema evolution checked mechanically in CI.
- Deadlines and cancellation propagate across calls.
- Keep the browser path plain HTTP/JSON.

## Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| gRPC for all internal calls (chosen) | One protocol. Generated clients and servers from `.proto`. `buf lint` and `buf breaking` guard the schema. Native deadlines and cancellation. | Needs a dedicated HTTP/2 port and Protobuf tooling (`buf`, `Grpc.Tools`). Not callable from a browser. Pact needs a plugin binary. Streaming is out of scope. |
| HTTP/JSON with OpenAPI (ADR-001 default, rejected) | Easy to call and debug with any HTTP client. No extra tooling. Same protocol as the browser path. | Client and contract are maintained by hand and can drift. No built-in deadline propagation. Weaker automated breaking-change checks. Leaves gRPC and HTTP/JSON side by side. |
| Status quo: gRPC for the price query only | No migration work. | Keeps two protocols and two contract-testing styles. Rejected as the problem this ADR removes. |

## Decision & Consequences

**Decision.** Synchronous service-to-service calls use gRPC (unary RPCs). Browser and Next.js to backend stays HTTP/JSON. Asynchronous integration events stay on RabbitMQ through Wolverine.

Defaults chosen without further discussion, open to change:

- **Contracts.** `.proto` files live only in `src/Contracts/<service>/v1/`. Package is `<service>.v1`. Lint rules are buf `STANDARD`, breaking rules are `FILE`. Each RPC gets its own service named `<Rpc>Service`, which matches one vertical slice per RPC.
- **Contracts defined now.** `catalog.v1.BookPriceService/GetBookPrice` (Basket to Catalog), `catalog.v1.BookSnapshotService/GetBookSnapshots` and `basket.v1.BasketService/GetBasket` (both for Ordering). Only `GetBookPrice` is implemented. The others get a server and client when their consumer is built.
- **Servers.** A gRPC RPC is a slice in `Features/<Feature>/<Slice>`. gRPC listens on its own HTTP/2 port, never on the public HTTP port.
- **Clients.** A typed interface in the consumer's `Infrastructure` (`ICatalogClient`, `IBasketClient`). Every call sets a deadline. Retry and circuit breaker come from `Microsoft.Extensions.Http.Resilience` (`AddStandardResilienceHandler`) on the client's `HttpClient`.
- **Credentials.** Unchanged: a shared service key in the `x-service-key` metadata, read from configuration. The identity decision stays an open question in ADR-001.
- **Generated code.** `Grpc.Tools` generates it at build time under `obj/`. It is never committed or edited.
- **Gateway.** Internal gRPC services are never routed through the public gateway.
- **Contract tests.** ADR-001's Pact requirement stays. Pact now runs through PactNet 5.1.0 with `PactNet.Extensions.Grpc` 0.1.0 and the `pact-protobuf-plugin` 0.8.0, installed with `pact-plugin-cli`. Verified on 2026-12-11: PactNet 5.1.0 supports synchronous plugin interactions including gRPC unary calls, and does not support streaming or asynchronous plugin interactions. `PactNet.Extensions.Grpc` has one release, 0.1.0 (2026-12-02), so expect rough edges. `buf breaking` covers the schema, Pact covers behavior. If the plugin proves unworkable in CI, the fallback is `buf breaking` plus one in-process server test per client.

**Consequences.**

- Easier: one protocol, generated types, mechanical schema checks.
- Harder: gRPC needs a second port per service and the `buf` toolchain in dev and CI. The Pact gRPC path adds a plugin binary to every machine that runs contract tests.
- The standard resilience handler sees HTTP and transport failures. A gRPC status such as `UNAVAILABLE` arrives with HTTP 200 and is not retried by it. Clients must map those statuses themselves if they need retry.
- `/internal/v1` HTTP endpoints are no longer planned for service-to-service calls.
- Follow-up: update `AGENTS.md` and `.agents/rules/docs-sync.md`, define the protos, and migrate the Basket client to `ICatalogClient`.

## Compliance Criteria

- `grep`: no `.proto` file exists outside `src/Contracts`. Checked by `mise run docs-check`.
- `grep`: no committed `.cs` file under `src/` contains "Generated by the protocol buffer compiler". Checked by `mise run docs-check`.
- `grep`: every file that calls `AddGrpcClient` also calls `AddStandardResilienceHandler`. Checked by `mise run docs-check`.
- `grep`: when `src/Gateway` exists, nothing in it mentions `grpc`, so no internal gRPC service is routed publicly. Checked by `mise run docs-check`. Vacuous until a gateway exists.
- `ci`: `mise run proto-check` (`buf lint` and `buf breaking` against `main`) passes in the `proto` job of `backend-ci.yml`.
- `test`: no service project references another service's project. Architecture test `Services_do_not_reference_each_others_projects`.
- `test`: every gRPC client has a Pact consumer test and every gRPC server a Pact provider verification. Run by `mise run test`.
