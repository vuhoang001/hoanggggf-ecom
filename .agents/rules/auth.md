---
trigger: model_decision
description: Use when wiring auth/JWT checks into any service's Program.cs, or adding a new service that must validate caller identity.
---

# Auth across services

`Users` is the one JWT issuer. Every other service validates tokens itself — never call `Users` per request.

- Validate locally against `Users`' JWKS endpoint (RS256). Claim shape: `sub`, `role` (`shopper`/`admin`), `exp`, `iat`, `iss`, `aud`.
- HTTP: `AddAuthentication().AddJwtBearer(...)` + `[Authorize]`/`RequireAuthorization`, as normal.
- gRPC (only if an end-user token ever reaches a gRPC endpoint): same `JwtBearer`/`Authorize` pipeline via an interceptor. Internal service-to-service gRPC (e.g. Basket → Catalog) keeps using `x-service-key`; this rule does not apply to it.
- Ownership: a `shopper` acts only on their own resources (JWT `sub` must match the relevant `{userId}`); `admin` can act on any.
- Revocation: on `UserBlocked`/`UserUnblocked`/`UserRoleChanged` events, update a local cache (Redis if the service has one) and check it on every request alongside the JWT. A blocked/changed user must be rejected on their very next request, not whenever their access token expires.
- No shared cross-language auth SDK. A service in any language implements this against the documented claim shape and JWKS URL, not a library.
