# Users/Auth service — design

## Intent and why

The shop has no identity today. `userId` on Basket's endpoints is a bare,
unauthenticated `Guid` — anyone who guesses it can read or write someone
else's basket. ADR-001 already names the eventual default (one internal JWT
issuer, `shopper`/`admin` roles) and gates Basket's HTTP endpoints behind
`app.Environment.IsDevelopment()` specifically until that lands. This design
is that piece: a self-built `Users` service that owns registration, login,
and role management, plus how every other service (not just Basket) checks
a caller's identity without calling `Users` on every request.

Building it in-house (instead of an external IdP such as Keycloak) was a
deliberate choice, made for the learning value of writing the auth-critical
code by hand — not because an IdP was found lacking.

## Goals

- A user can register with email + password and is immediately usable
  (shopper role), no email confirmation step.
- Login returns a short-lived access token (a JWT) and a longer-lived
  refresh token. The refresh token is the only thing that can renew a
  session; it is stored server-side (hashed) so it can be revoked.
- Logging in from a second device revokes whatever refresh token the user
  previously held — one live session per user at a time.
- Logout revokes the current refresh token server-side.
- Forgot password: an emailed OTP code (not a link) that the user submits
  with the new password.
- Promoting a user to `admin` is a real authenticated endpoint (admin-only),
  not a manual database edit. The very first admin is seeded once at setup.
- Blocking/unblocking a user is a real authenticated endpoint (admin-only),
  separate from role — a `shopper` or an `admin` can be blocked independently
  of their role (my call: a boolean flag, not a third role value).
- A user that is blocked, or whose role changes, stops being able to act
  **immediately** — not "whenever their access token happens to expire."
  This is the one requirement that overrides the usual stateless-JWT
  pattern (see Constraints).
- Every other service (HTTP or gRPC, .NET today, possibly other languages
  later) can check a caller's identity by validating the JWT itself, with no
  synchronous call back to `Users` on the request path.
- Catalog's `CreateBook`/`UpdateBook` endpoints — currently mapped with no
  guard at all, not even the `IsDevelopment()` gate Basket has — get the
  same treatment now, not later: `[Authorize(Roles = "admin")]` per
  `.agents/rules/auth.md`. Confirmed in scope for this round.

## Non-goals (explicitly out of scope here)

- Email verification on signup.
- Self-service promotion to `admin`.
- Multiple concurrent sessions per user (multi-device login).
- Propagating the end user's identity through internal gRPC calls
  (Basket → Catalog, etc.). Those keep using the existing service-level
  credential (`x-service-key`) and explicit request parameters, as they do
  today — this design does not change that.
- A shared cross-language auth SDK/library. The "contract" for other
  languages is a documented claim shape plus a JWKS endpoint, not code.
- Building Ordering's or Rating's side of this (neither has any code yet).
  The pattern this design settles for Basket/Catalog is the template they
  copy once they exist.

## Anti-goals

None named yet. The user expects some to show up later (said explicitly:
"chưa có, nhưng sau này sẽ có") — when they do, add them here before
changing behavior to accommodate them.

## Constraints

- New service beyond ADR-001's five (`Catalog`, `Basket`, `Ordering`,
  `Rating`, `Notification`) — **needs a new ADR before any code**, per
  `AGENTS.md`'s "a change that contradicts an ADR needs a new ADR first."
  This design document is the input to that ADR's interview
  (`.agents/rules/new-adr.md`), not a replacement for it.
- Stateless JWT validation (no DB round-trip per request) is the whole
  reason other services don't need to call `Users`. But "block instantly"
  needs the opposite: some state that every service can check *without*
  reverting to a synchronous call. Resolved via events, not calls (below).
- `Users` needs its own PostgreSQL store (password hashes, refresh tokens,
  reset OTPs). Per the existing "no reading another service's database"
  rule, every other service's view of a user comes only from the JWT's
  claims or from `Users`' events — never a direct read of its tables.
- Password hashing must use a vetted library
  (`Microsoft.AspNetCore.Identity.PasswordHasher<T>`), never hand-rolled
  crypto.

## Decided (the "how")

### Tokens

- Access token: JWT, RS256, short-lived. Carries `sub` (user id), `role`
  (`shopper` or `admin`), standard `exp`/`iat`/`iss`/`aud`.
- Refresh token: opaque random value, stored server-side as a hash (never
  the raw value) alongside its expiry and a revoked flag. One row is "the"
  live session for a user — issuing a new one on login invalidates the
  previous row (sets it revoked, or simply overwrites it; builder's call
  which is simpler given the "one session" rule).
- `POST /api/v1/auth/refresh` **rotates**: it issues a brand new refresh
  token value and invalidates the one just used, in addition to minting a
  new access token (my call — standard practice, and the only way to detect
  a stolen, already-used refresh token being replayed). It looks up the
  stored refresh token, confirms it is not revoked/expired, and **also
  checks the user is not blocked and re-reads their current role** before
  minting anything. This is the first of two revocation paths (see below) —
  it bounds exposure to, at most, one access-token lifetime even if the
  event path were somehow delayed.
- `POST /api/v1/auth/logout` revokes the current refresh token row.

### Instant revocation (the hard requirement)

Per-request JWT validation stays local (no call to `Users`), but "blocked
right now" can't wait for the access token to expire. `Users` publishes
`UserBlocked` / `UserRoleChanged` as integration events (outbox + RabbitMQ,
same mechanism Catalog already uses for `BookCreated`/`BookUpdated`).

Every service that enforces authorization (Basket and Catalog now; Ordering
and Rating once they exist) subscribes to these events and keeps a small
local revocation cache
— Basket already has Redis, so a Redis set of blocked user ids (or a hash
of user id → current role) is the natural fit; a non-Redis service would
keep the equivalent locally. On each request, after the JWT signature
checks out, the service also checks this cache. A blocked user's token
fails the cache check on the very next request after the event is
delivered — no minutes-long window.

This is the one place this design intentionally reintroduces state into an
otherwise stateless-JWT story. It is scoped to exactly the two events above,
not a general "ask Users about everything" cache.

### Cross-service contract

- `Users` exposes a JWKS endpoint (`/.well-known/jwks.json`) with its RS256
  public key(s). Any service, any language, validates tokens locally
  against it — no shared library required, only a documented claim shape
  (`sub`, `role`, `exp`, `iss`, `aud`) and the JWKS URL.
- HTTP services: standard `AddAuthentication().AddJwtBearer(...)` pointed at
  the JWKS URL, `[Authorize]`/`RequireAuthorization` as normal.
- gRPC services (internal): same validation, applied via a gRPC interceptor
  — ASP.NET Core's gRPC integration shares the same `JwtBearer`/`Authorize`
  pipeline as HTTP. Only relevant if a gRPC endpoint is ever called with an
  end-user's token in hand; today's internal gRPC calls (Basket → Catalog)
  are service-to-service and keep using `x-service-key`, unaffected by this.

### Admin provisioning

- `POST /api/v1/users/{userId}/role` (or similar — builder's call on exact
  shape), `[Authorize(Roles = "admin")]`. Sets a user's role; also the
  trigger for the `UserRoleChanged` event above.
- `POST /api/v1/users/{userId}/block` and `/unblock`, `[Authorize(Roles =
  "admin")]`. Sets the boolean blocked flag; trigger for `UserBlocked`
  (and an analogous `UserUnblocked`, my call to add — the revocation cache
  needs a way to clear an entry, not just set one).
- First admin: seeded once (migration or startup seed, builder's call on
  mechanism), so there is a bootstrap admin to call that endpoint at all.

### Token transport (client → service)

Bearer token in the `Authorization` header, not a cookie (my call). No
frontend exists yet to force the cookie-vs-header tradeoff (httpOnly cookie
+ CSRF concerns vs header + XSS concerns) one way or the other; a header is
the simpler default for an API with no browser client yet, and this is
easy to revisit once the Next.js frontend's own session strategy is
designed (`docs/roadmap.md` Phase 13).

### Clean cutover, no migration

Basket's routes are `IsDevelopment()`-gated specifically because real JWT
ownership isn't wired up yet — there is no live, non-development data tied
to bare `userId` Guids today. This is a clean cutover: no user-data
migration step is needed when `Users` and the JWT check land.

### Notification has no "send an email" capability yet

`src/Services/Notification` is currently an empty skeleton (no `.cs` files
beyond generated ones) — it does not yet consume any event or send any
email, including for `BookCreated`/`BookUpdated`. Rather than size that
whole first-feature build into this round, it's explicitly deferred:
`Users` publishes `PasswordResetRequested` and stops there. `docs/roadmap.md`
Phase 8 (Notification) now carries a reminder to wire a consumer for it
once `IEmailSender` exists. Until then, forgot-password is testable
end-to-end except for the email actually arriving.

### Password reset

- `POST /api/v1/auth/forgot-password` generates an OTP, stores it hashed
  with an expiry (and, builder's call, an attempt counter to blunt
  brute-forcing a short numeric code), and publishes a
  `PasswordResetRequested` event — same outbox pattern as everywhere else.
  **Pending:** actually consuming that event and sending the email is
  deferred until Notification gets its first real feature (see "What's
  left to the builder" and `docs/roadmap.md` Phase 8, which now carries a
  reminder to wire this in at that point). This round builds and tests the
  Users side (OTP generation, storage, the event) without a live email
  going out yet.
- `POST /api/v1/auth/reset-password` takes email + OTP + new password,
  verifies, updates the password hash, and should also revoke the user's
  current refresh token (force re-login everywhere) — builder's call to
  confirm, but consistent with "a password reset means old sessions die."

## What's left to the builder

- Exact access/refresh token lifetimes.
- Exact OTP shape (length, character set, expiry, max attempts).
- Exact request/response DTOs for each endpoint.
- Where the RS256 signing key pair lives and how it's provisioned locally
  (a dev-only generated key is fine to start; rotation is out of scope for
  now, not named as a goal above).
- `Users`' own database schema (Users, RefreshTokens, PasswordResetOtps
  tables) and migrations, following this repo's existing EF Core/migration
  conventions.
- The exact shape of the revocation cache in Basket (Redis key layout,
  TTL if any) and the consumer that updates it from `UserBlocked`/
  `UserRoleChanged`.
- Removing Basket's `IsDevelopment()` endpoint guard once the JWT
  middleware and ownership check (JWT `sub` must match the `{userId}` route
  parameter, unless `role == admin`) are in place.
- Adding the same JWT middleware to Catalog plus `[Authorize(Roles =
  "admin")]` on `CreateBook`/`UpdateBook` — there is no existing guard to
  remove there, just none in place today.
- Catalog has no Redis today; its revocation-cache mechanism (in-memory,
  or adding Redis) is the builder's call.

## Next step

A new ADR (per `.agents/rules/new-adr.md`) adding `Users` as a sixth
service and recording the decisions above, before any code is written.
