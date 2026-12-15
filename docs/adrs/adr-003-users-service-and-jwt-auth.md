# ADR-003 — Users service and JWT authentication/authorization

> **Decision:** Build a self-hosted `Users` service that issues JWTs; every service validates JWTs locally against the JWKS and enforces ownership/role itself, with block/role changes propagated as integration events into a per-service revocation cache.
> **Why:** Close the Basket ownership and Catalog admin-endpoint gaps now, without a per-request synchronous dependency on `Users`, while still rejecting a blocked or role-changed caller on their very next request.
> **Rejected:** An external IdP (less control and learning value); and calling `Users` synchronously on every request (chatty, a hard runtime dependency, defeats the stateless JWT).
> **Impact:** `Users` becomes security-critical (password hashing, refresh-token rotation, OTP limits); every enforcing service keeps a small event-fed revocation cache; synchronous token checks and hand-rolled password hashing are forbidden.

size: long: ADR-003 records the auth model, options, consequences and compliance criteria for a security-critical service — intentionally long.

- **Status** — Accepted. Supersedes in part [ADR-001](adr-001-scope-and-stack.md): the "Open questions / deferred" bullet "Xác thực và định tuyến — default, revisit later", and, in "Ngoại lệ gRPC cho truy vấn giá của Basket", the closing sentence "Các route giỏ hiện chỉ bật trong môi trường Development trong khi quyền sở hữu giỏ qua JWT chưa được triển khai." The rest of ADR-001 stands.
- **Date** — 2026-12-11

## Context

Basket's HTTP endpoints take a bare `userId` route parameter with no authentication — anyone who knows a `Guid` can read or write someone else's basket. ADR-001 named this explicitly as deferred (ownership via JWT, not yet implemented) and gated Basket's endpoints behind `app.Environment.IsDevelopment()` until it landed. Catalog's `CreateBook`/`UpdateBook` endpoints — meant to be backoffice/admin-only per ADR-001's scope — have no guard of any kind today, in any environment.

## Decision Drivers

- Close the Basket ownership gap and the Catalog admin-endpoint gap now, not "later" — ADR-001's env-gate on Basket was explicitly a placeholder for this.
- No per-request synchronous dependency on the new service from any other service — every service must be able to validate a caller locally.
- A caller who is blocked, or whose role changes, must be rejected on their very next request — not whenever a cached access token happens to expire.
- Password handling is the single highest-risk piece of code in this decision; it must use a vetted library, never hand-rolled cryptography.
- Keep the door open to a future non-.NET service without committing to a shared code library now.

## Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| External IdP (e.g. Keycloak) issues and owns identity | Battle-tested login/password handling, MFA available later, less code to write and audit | Another container to run and learn; less control/learning value; still need a thin local profile if app-specific fields are ever needed |
| Self-built `Users` service, own PostgreSQL, issues JWT itself | Full control, learning value, fits the project's existing slice/Wolverine/outbox conventions exactly | Highest-risk code in the project to get wrong (password storage, token issuance); no free MFA/account-recovery tooling |
| Call `Users` synchronously from every other service on every request | Simplest mental model, always-fresh identity data | Chatty, adds a hard runtime dependency between every service and `Users`, defeats the point of a stateless JWT |
| JWT validated locally everywhere + event-driven revocation cache for block/role-change | Stateless per-request validation (fast, no new runtime dependency), still rejects a blocked user on the next request, works the same for HTTP and gRPC, works for a future non-.NET service against a documented contract | Reintroduces a small amount of local state (a revocation cache) that each service must keep in sync via events |

## Decision & Consequences

**Decision.** Build a self-hosted `Users` service (sixth service, own PostgreSQL) that owns registration, login (JWT access token + rotating refresh token), logout, forgot-password (OTP), and admin-granted role/block management. Every other service validates JWTs locally against `Users`' JWKS endpoint and enforces ownership/role itself; block and role changes propagate as integration events (`UserBlocked`, `UserUnblocked`, `UserRoleChanged`) that each enforcing service caches locally for near-instant revocation. Basket's `IsDevelopment()` endpoint guard is removed once its JWT/ownership check is in place; Catalog's `CreateBook`/`UpdateBook` gain `admin`-only authorization in the same round. The cross-service contract (claim shape, JWKS, no shared SDK, gRPC handling) is recorded as a standing rule in `.agents/rules/auth.md`, not just this ADR, so it applies automatically to every future service.

**Consequences.**

- Easier: any service (including a future non-.NET one) authorizes a caller with a local, offline check — no new runtime dependency on `Users`.
- Harder: `Users` becomes a security-critical service that must be built and reviewed with more care than the others (password hashing, refresh-token storage and rotation, OTP brute-force limits). Every enforcing service now also owns a small revocation cache that must stay correctly subscribed to `Users`' events.
- Forbidden from here on: any service calling `Users` synchronously to check a token on the request path; any service hand-rolling password hashing; self-service promotion to `admin`.
- Follow-up, explicitly deferred: the OTP email is not actually sent by this work. `Users` publishes `PasswordResetRequested` and stops; `docs/roadmap.md` Phase 8 (Notification) carries the reminder to add the consumer once Notification has its first `IEmailSender` capability.
- Defaults not interviewed, chosen as the simplest option, overridable later: OTP is 6 digits, expires in 10 minutes, and allows at most 5 verification attempts; the RS256 signing key starts as a locally generated dev key with no rotation plan; Catalog's revocation cache mechanism (in-memory vs. adding Redis) is left to whoever builds it, since Catalog has no Redis today.

## Compliance Criteria

- `grep`: a `src/Services/Users/Users.csproj` exists, and the assembly name equals the project filename (same rule every other service follows).
- `grep`: `src/Services/Basket/Program.cs` no longer wraps its `endpoint.Map(app)` loop in `if (app.Environment.IsDevelopment())`.
- `grep`: `src/Services/Catalog/Features/Books/CreateBook/Endpoint.cs` and `.../UpdateBook/Endpoint.cs` each call `.RequireAuthorization(...)` (or an equivalent admin-role check) on their mapped route.
- `grep`: no file under `src/` contains a hand-rolled password hash/compare (i.e. no `SHA256`/`MD5`/`Rfc2898DeriveBytes` call near a field named like `password`); `Users` uses `Microsoft.AspNetCore.Identity.PasswordHasher<T>`.
- `test`: an unauthenticated request to a Basket endpoint returns 401; a `shopper` JWT for user A requesting user B's basket returns 403; an `admin` JWT can access any basket.
- `test`: an unauthenticated (or non-admin) request to Catalog's `CreateBook`/`UpdateBook` returns 401/403.
- `test`: `/api/v1/auth/refresh` rejects a refresh token belonging to a user whose `UserBlocked` event has been processed, even before the access token's own expiry.
- `test`: logging in from a second session revokes the previously issued refresh token; the old refresh token fails on `/api/v1/auth/refresh` afterward.
- `ci`: `mise run build` and `mise run test` pass with `Users` and the Basket/Catalog changes included.
