# Users Service Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the `Users` service (registration, login, JWT issuance with rotating refresh tokens, logout, OTP-based password reset, admin-granted role/block management, JWKS) and the shared `BuildingBlocks` auth primitives every other service will reuse — all testable end-to-end without touching Basket or Catalog yet.

**Architecture:** `Users` follows this repo's existing slice shape (`Features/<Feature>/<Slice>` with Command/Handler/Validator/Endpoint, `Mediator.SourceGenerator`, EF Core + Wolverine outbox over PostgreSQL + RabbitMQ) — the same shape Catalog already uses. The two genuinely new, reusable pieces (JWT validation wiring and a revocation cache fed by `UserBlocked`/`UserUnblocked`/`UserRoleChanged` events) go in `src/BuildingBlocks` so Basket and Catalog can consume them unchanged in later plans, and `Users` itself is the first consumer (it authorizes its own admin endpoints with them).

**Tech Stack:** .NET 10, ASP.NET Core Minimal APIs, EF Core (Npgsql), Wolverine (outbox + RabbitMQ), `Mediator.SourceGenerator`, FluentValidation, Vogen, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.Extensions.Identity.Core` (`PasswordHasher<T>`), `System.IdentityModel.Tokens.Jwt`, TUnit + Shouldly + Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-11-users-auth-service-design.md` and `docs/adrs/adr-003-users-service-and-jwt-auth.md` — read both; this plan does not restate their reasoning, only the decisions that bind a task.

## Global Constraints

- Access token TTL: 15 minutes. Refresh token TTL: 14 days. (ADR-003.)
- One live refresh token per user; a new login invalidates the previous one. (Design doc "Tokens".)
- `/api/v1/auth/refresh` rotates: issues a new refresh token value and invalidates the one just used, and re-checks the user is not blocked and re-reads their current role before minting anything. (Design doc, ADR-003 Compliance Criteria.)
- Password hashing: `Microsoft.AspNetCore.Identity.PasswordHasher<T>` only — no hand-rolled hashing. (ADR-003 Constraints, Compliance Criteria.)
- JWT: RS256, claims `sub` (user id, `"D"` format string), `role` (`"shopper"` or `"admin"`, lowercase), standard `exp`/`iat`/`iss`/`aud`. `iss` = `"hoanggggf-ecom-users"`, `aud` = `"hoanggggf-ecom"`. (Design doc "Cross-service contract".)
- OTP: 6 digits, expires in 10 minutes, max 5 verification attempts. (ADR-003 Consequences, "defaults not interviewed".)
- Blocking is a boolean flag independent of role, not a third role value. (ADR-003 Goals.)
- `Users` publishes `PasswordResetRequested` and stops — no email is actually sent by this plan. Notification wiring is explicitly out of scope here. (Design doc, ADR-003 follow-up.)
- No service, including `Users` itself calling out to anything else, may call another service synchronously to check a token. Validation is always local to the JWKS the caller already fetched. (ADR-003 Decision Drivers.)
- Table/column names: `snake_case`. Assembly name must equal the project filename. Seal concrete classes by default. `CancellationToken` propagated throughout. (`.agents/rules/csharp.md`, `AGENTS.md`.)
- No package versions in any `.csproj` — only in `Directory.Packages.props`. (`AGENTS.md` Never do.)

## Review Focus

- **Account enumeration.** Login for a nonexistent email and login for a wrong password must return the identical 401 shape; `forgot-password` must always return 202 whether or not the email is registered. A reasonable attacker should learn nothing about which emails exist. Tests: Task 7 (Login), Task 13 (ForgotPassword).
- **Email identity is case/whitespace-insensitive.** `" User@Example.com "` and `"user@example.com"` must be the same account — duplicate registration rejected, login works with either casing. Tests: Task 2 (Domain), Task 6 (Register).
- **An expired-but-correctly-signed JWT must still be rejected.** A token whose `exp` is in the past, signed with the right key, must fail authorization on an admin endpoint — expiry is not optional just because the signature checks out. Test: Task 9 (SetRole / JWT wiring).
- **Refresh-token replay.** Using a refresh token a second time after it has already been rotated out (or explicitly revoked via logout) must fail, not silently succeed — this is the whole point of rotation. Test: Task 11 (Refresh), Task 12 (Logout).
- **OTP expiry is enforced, not just the attempt counter.** A correct OTP submitted after its 10-minute window must still be rejected. Test: Task 13 (ForgotPassword/ResetPassword).

---

## File Structure

```
src/Contracts/IntegrationEvents/Events/
  UserBlocked.cs, UserUnblocked.cs, UserRoleChanged.cs, PasswordResetRequested.cs

src/BuildingBlocks/Auth/
  JwtAuthenticationExtensions.cs      (AddUsersJwtAuthentication, "admin" policy)
  IUserRevocationCache.cs
  InMemoryUserRevocationCache.cs
  RedisUserRevocationCache.cs
  UserRevocationCacheEventHandlers.cs (Wolverine handlers for the 3 revocation events)

src/Services/Users/
  Users.csproj, Program.cs
  Domain/AggregatesModel/Users/UserId.cs, UserRole.cs, User.cs, RefreshToken.cs, PasswordResetOtp.cs
  Infrastructure/UsersDbContext.cs, SigningKeyProvider.cs, JwtTokenService.cs
  Features/IEndpoint.cs
  Features/Auth/Register/{Command,Handler,Validator,Endpoint}.cs
  Features/Auth/Login/{Command,Handler,Endpoint}.cs
  Features/Auth/Refresh/{Command,Handler,Endpoint}.cs
  Features/Auth/Logout/{Command,Handler,Endpoint}.cs
  Features/Auth/ForgotPassword/{Command,Handler,Validator,Endpoint}.cs
  Features/Auth/ResetPassword/{Command,Handler,Validator,Endpoint}.cs
  Features/Jwks/Endpoint.cs
  Features/Admin/SetRole/{Command,Handler,Endpoint}.cs
  Features/Admin/BlockUser/{Command,Handler,Endpoint}.cs
  Features/Admin/UnblockUser/{Command,Handler,Endpoint}.cs

tests/hoanggggf-ecom.UsersTests/
  hoanggggf-ecom.UsersTests.csproj
  UserTests.cs, UsersDbContextTests.cs, JwtTokenServiceTests.cs, JwksEndpointTests.cs,
  RegisterTests.cs, LoginTests.cs, SetRoleTests.cs, BlockUserTests.cs,
  RefreshTests.cs, LogoutTests.cs, ForgotPasswordResetPasswordTests.cs

tests/hoanggggf-ecom.BuildingBlocksTests/   (new test project)
  hoanggggf-ecom.BuildingBlocksTests.csproj
  InMemoryUserRevocationCacheTests.cs, RedisUserRevocationCacheTests.cs,
  UserRevocationCacheEventHandlersTests.cs

src/Aspire/AppHost/Program.cs   (modify: register users-api)
Directory.Packages.props        (modify: add 4 package versions)
```

---

### Task 1: Scaffold `Users` project and its test project

**Files:**
- Create: `src/Services/Users/Users.csproj`
- Create: `src/Services/Users/Program.cs`
- Create: `tests/hoanggggf-ecom.UsersTests/hoanggggf-ecom.UsersTests.csproj`
- Create: `tests/hoanggggf-ecom.UsersTests/UsersSmokeTests.cs`
- Modify: `Directory.Packages.props`

**Interfaces:**
- Produces: a buildable, empty `Users` service with assembly name `Users`, mapping no routes yet, picked up by `ServiceArchitectureTests` and by `docs-check`'s "every service with code has tests" rule.

- [ ] **Step 1: Add package versions**

Add to `Directory.Packages.props` (verified against nuget.org for `net10.0` during planning — do not re-guess versions):

```xml
<PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.16" />
<PackageVersion Include="Microsoft.Extensions.Identity.Core" Version="10.0.16" />
<PackageVersion Include="Microsoft.Bcl.Cryptography" Version="10.0.16" />
<PackageVersion Include="System.IdentityModel.Tokens.Jwt" Version="8.25.0" />
```

`Microsoft.Bcl.Cryptography` must also be an explicit top-level `PackageReference` in `Users.csproj` (not just a pinned transitive version) — without it, restore pulls a transitive `10.0.2` that triggers `NU1903` (a known high-severity advisory). Confirmed by a scratch restore during planning.

- [ ] **Step 2: Create `Users.csproj`**

Mirror `src/Services/Catalog/Catalog.csproj`'s shape (`Microsoft.NET.Sdk.Web`), but `Users` has no gRPC surface:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup>
    <PackageReference Include="Aspire.Npgsql.EntityFrameworkCore.PostgreSQL" />
    <PackageReference Include="FluentValidation" />
    <PackageReference Include="Mediator.Abstractions" />
    <PackageReference Include="Mediator.SourceGenerator" PrivateAssets="all" />
    <PackageReference Include="Vogen" />
    <PackageReference Include="WolverineFx.EntityFrameworkCore" />
    <PackageReference Include="WolverineFx.Postgresql" />
    <PackageReference Include="WolverineFx.RabbitMQ" />
    <PackageReference Include="WolverineFx.RuntimeCompilation" />
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" />
    <PackageReference Include="Microsoft.Extensions.Identity.Core" />
    <PackageReference Include="Microsoft.Bcl.Cryptography" />
    <PackageReference Include="System.IdentityModel.Tokens.Jwt" />
    <ProjectReference Include="../../Contracts/Contracts.csproj" />
    <ProjectReference Include="../../BuildingBlocks/BuildingBlocks.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Create a minimal `Program.cs`**

`public sealed class Program { public static async Task Main(string[] args) { var builder = WebApplication.CreateBuilder(args); await using var app = builder.Build(); await app.RunAsync(); } }` — just enough to be a real, runnable ASP.NET Core app. Later tasks add everything else.

- [ ] **Step 4: Create the test project**

Mirror `tests/hoanggggf-ecom.CatalogTests/hoanggggf-ecom.CatalogTests.csproj` exactly (same `OutputType`/`RootNamespace` pattern, `RootNamespace` = `Users.Tests`), referencing `Microsoft.AspNetCore.Mvc.Testing`, `Shouldly`, `Testcontainers.PostgreSql`, `Testcontainers.RabbitMq`, `TUnit`, and `../../src/Services/Users/Users.csproj`.

- [ ] **Step 5: Write one real smoke test**

```csharp
[Test]
public void Users_project_name_matches_the_assembly()
{
    typeof(Program).Assembly.GetName().Name.ShouldBe("Users");
}
```

- [ ] **Step 6: Run `mise run build` and `mise run test`**

Expected: both succeed; the new project and test appear in the output.

- [ ] **Step 7: Commit**

```bash
git add src/Services/Users tests/hoanggggf-ecom.UsersTests Directory.Packages.props
git commit -m "feat(users): scaffold Users service and test project"
```

---

### Task 2: `User` aggregate

**Files:**
- Create: `src/Services/Users/Domain/AggregatesModel/Users/UserId.cs`
- Create: `src/Services/Users/Domain/AggregatesModel/Users/UserRole.cs`
- Create: `src/Services/Users/Domain/AggregatesModel/Users/User.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/UserTests.cs`

**Interfaces:**
- Produces: `UserId` (Vogen `Guid` value object, `UserId.New()`), `UserRole { Shopper, Admin }`, `User` with `Id`, `Email`, `PasswordHash`, `Role`, `IsBlocked`, `CreatedAt`, `static User Register(string email, string passwordHash)`, `void ChangeRole(UserRole role)`, `void Block()`, `void Unblock()`, `void SetPasswordHash(string passwordHash)`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public void Register_normalizes_email_to_lowercase_and_trims_it()
{
    var user = User.Register("  User@Example.com  ", "hash");
    user.Email.ShouldBe("user@example.com");
}

[Test]
public void Register_rejects_an_empty_email()
{
    Should.Throw<ArgumentException>(() => User.Register("   ", "hash"));
}

[Test]
public void New_user_is_a_shopper_and_not_blocked()
{
    var user = User.Register("a@b.com", "hash");
    user.Role.ShouldBe(UserRole.Shopper);
    user.IsBlocked.ShouldBeFalse();
}

[Test]
public void Block_then_unblock_round_trips()
{
    var user = User.Register("a@b.com", "hash");
    user.Block();
    user.IsBlocked.ShouldBeTrue();
    user.Unblock();
    user.IsBlocked.ShouldBeFalse();
}
```

- [ ] **Step 2: Run tests to verify they fail** — `UserId`/`UserRole`/`User` don't exist yet.

- [ ] **Step 3: Implement `UserId`**

Mirror `BookId.cs` exactly: `[ValueObject<Guid>] public readonly partial struct UserId { public static UserId New() => From(Guid.CreateVersion7()); }`.

- [ ] **Step 4: Implement `UserRole`**

```csharp
public enum UserRole { Shopper, Admin }
```

- [ ] **Step 5: Implement `User`**

Private constructor + the members in Interfaces above. `Register` normalizes email with `.Trim().ToLowerInvariant()` and throws `ArgumentException` via `ArgumentException.ThrowIfNullOrWhiteSpace` if empty (mirror `Book.NormalizeTitle`'s style). `CreatedAt` set to `DateTimeOffset.UtcNow` inside `Register`.

- [ ] **Step 6: Run tests to verify they pass**

- [ ] **Step 7: Commit**

```bash
git add src/Services/Users/Domain tests/hoanggggf-ecom.UsersTests/UserTests.cs
git commit -m "feat(users): add User aggregate"
```

---

### Task 3: `RefreshToken`, `PasswordResetOtp`, and `UsersDbContext`

**Files:**
- Create: `src/Services/Users/Domain/AggregatesModel/Users/RefreshToken.cs`
- Create: `src/Services/Users/Domain/AggregatesModel/Users/PasswordResetOtp.cs`
- Create: `src/Services/Users/Infrastructure/UsersDbContext.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/UsersDbContextTests.cs`

**Interfaces:**
- Consumes: `User`, `UserId` (Task 2).
- Produces: `RefreshToken { Guid Id, UserId UserId, string TokenHash, DateTimeOffset ExpiresAt, bool Revoked }` with `static RefreshToken Issue(UserId userId, string tokenHash, DateTimeOffset expiresAt)` and `void Revoke()`. `PasswordResetOtp { Guid Id, UserId UserId, string CodeHash, DateTimeOffset ExpiresAt, int AttemptCount, bool Used }` with `static PasswordResetOtp Issue(UserId userId, string codeHash, DateTimeOffset expiresAt)`, `void RecordFailedAttempt()`, `void MarkUsed()`. `UsersDbContext(DbContextOptions<UsersDbContext>) : DbContext` with `DbSet<User> Users`, `DbSet<RefreshToken> RefreshTokens`, `DbSet<PasswordResetOtp> PasswordResetOtps`.

- [ ] **Step 1: Write the failing test**

```csharp
[Test]
public async Task Saves_and_reloads_a_user_with_a_refresh_token_and_an_otp(CancellationToken cancellationToken)
{
    await using var postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    await postgres.StartAsync(cancellationToken);
    var options = new DbContextOptionsBuilder<UsersDbContext>()
        .UseNpgsql(postgres.GetConnectionString()).Options;
    await using var context = new UsersDbContext(options);
    await context.Database.EnsureCreatedAsync(cancellationToken);

    var user = User.Register("a@b.com", "hash");
    context.Users.Add(user);
    context.RefreshTokens.Add(RefreshToken.Issue(user.Id, "tokenhash", DateTimeOffset.UtcNow.AddDays(14)));
    context.PasswordResetOtps.Add(PasswordResetOtp.Issue(user.Id, "codehash", DateTimeOffset.UtcNow.AddMinutes(10)));
    await context.SaveChangesAsync(cancellationToken);

    (await context.Users.CountAsync(cancellationToken)).ShouldBe(1);
    (await context.RefreshTokens.SingleAsync(cancellationToken)).UserId.ShouldBe(user.Id);
    (await context.PasswordResetOtps.SingleAsync(cancellationToken)).UserId.ShouldBe(user.Id);
}

[Test]
public void Email_has_a_unique_index()
{
    // Assert via OnModelCreating metadata rather than a live DB round-trip:
    using var context = new UsersDbContext(new DbContextOptionsBuilder<UsersDbContext>()
        .UseNpgsql("Host=localhost;Database=unused").Options);
    var entity = context.Model.FindEntityType(typeof(User))!;
    entity.GetIndexes().ShouldContain(index => index.IsUnique && index.Properties.Single().Name == nameof(User.Email));
}
```

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Implement `RefreshToken` and `PasswordResetOtp`**

Same shape style as `User`: private constructor, static factory, mutation methods. `RecordFailedAttempt` does `AttemptCount = checked(AttemptCount + 1)`.

- [ ] **Step 4: Implement `UsersDbContext`**

Mirror `CatalogDbContext.cs`'s shape: call `modelBuilder.MapWolverineEnvelopeStorage("wolverine")`, then map each entity to `snake_case` tables (`users`, `refresh_tokens`, `password_reset_otps`), `id` columns with Vogen `HasConversion`, a **unique index on `User.Email`**, and a **unique index on `RefreshToken.UserId`** (this is the "one live session per user" invariant — conflicts are handled by the Login/Refresh handlers in later tasks, not by catching a DB exception here). `PasswordResetOtp` has no uniqueness constraint (a user can request several over time).

- [ ] **Step 5: Run tests to verify they pass**

- [ ] **Step 6: Run `mise run build` and `mise run test`**

- [ ] **Step 7: Commit**

```bash
git add src/Services/Users/Domain src/Services/Users/Infrastructure tests/hoanggggf-ecom.UsersTests/UsersDbContextTests.cs
git commit -m "feat(users): add RefreshToken, PasswordResetOtp and UsersDbContext"
```

---

### Task 4: Signing key and `JwtTokenService`

**Files:**
- Create: `src/Services/Users/Infrastructure/SigningKeyProvider.cs`
- Create: `src/Services/Users/Infrastructure/JwtTokenService.cs`
- Create: `tests/hoanggggf-ecom.UsersTests/AdjustableTimeProvider.cs` (test-only `TimeProvider`, reused by Tasks 9 and 13)
- Test: `tests/hoanggggf-ecom.UsersTests/JwtTokenServiceTests.cs`

**Interfaces:**
- Produces: `SigningKeyProvider` with `RSA Key { get; }` (generated once, 2048-bit, held for process lifetime — register as a singleton) and `string KeyId { get; }` (a stable id derived from the key, e.g. a hash of the public key, for the `kid` claim/JWKS). `JwtTokenService(SigningKeyProvider keyProvider, TimeProvider? timeProvider = null)` (defaults to `TimeProvider.System`) with `string IssueAccessToken(UserId userId, UserRole role)` and `ClaimsPrincipal? ValidateAccessToken(string token)` (returns `null` if invalid/expired/wrong signature).

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public void IssueAccessToken_contains_sub_role_and_expected_issuer_audience()
{
    var service = new JwtTokenService(new SigningKeyProvider());
    var token = service.IssueAccessToken(UserId.New(), UserRole.Admin);

    var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
    jwt.Issuer.ShouldBe("hoanggggf-ecom-users");
    jwt.Audiences.ShouldContain("hoanggggf-ecom");
    jwt.Claims.Single(c => c.Type == "role").Value.ShouldBe("admin");
}

[Test]
public void IssueAccessToken_expires_in_fifteen_minutes()
{
    var service = new JwtTokenService(new SigningKeyProvider());
    var token = service.IssueAccessToken(UserId.New(), UserRole.Shopper);
    var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
    (jwt.ValidTo - jwt.ValidFrom).ShouldBe(TimeSpan.FromMinutes(15));
}

[Test]
public void ValidateAccessToken_accepts_its_own_token_and_rejects_a_tampered_one()
{
    var service = new JwtTokenService(new SigningKeyProvider());
    var token = service.IssueAccessToken(UserId.New(), UserRole.Shopper);

    service.ValidateAccessToken(token).ShouldNotBeNull();
    service.ValidateAccessToken(token[..^2] + "xx").ShouldBeNull();
}

[Test]
public void ValidateAccessToken_rejects_an_expired_token()
{
    var provider = new SigningKeyProvider();
    var clock = new AdjustableTimeProvider { UtcNow = DateTimeOffset.UtcNow.AddHours(-1) };
    var expired = new JwtTokenService(provider, clock).IssueAccessToken(UserId.New(), UserRole.Shopper);
    new JwtTokenService(provider).ValidateAccessToken(expired).ShouldBeNull();
}
```

`AdjustableTimeProvider` is this plan's one time-control seam, used everywhere a test needs to move the clock (also Task 13). Define it once, in `tests/hoanggggf-ecom.UsersTests/AdjustableTimeProvider.cs`:

```csharp
internal sealed class AdjustableTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => UtcNow;
}
```

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Implement `SigningKeyProvider`**

`RSA.Create(2048)` once in the constructor; `KeyId` from `Convert.ToHexString(SHA256.HashData(Key.ExportRSAPublicKey()))[..16]`.

- [ ] **Step 4: Implement `JwtTokenService`**

```csharp
public sealed class JwtTokenService(SigningKeyProvider keyProvider, TimeProvider? timeProvider = null)
```

Use `System.IdentityModel.Tokens.Jwt`'s `JwtSecurityTokenHandler` to create and validate, `RsaSecurityKey(keyProvider.Key) { KeyId = keyProvider.KeyId }`, `SigningCredentials(..., SecurityAlgorithms.RsaSha256)`. `timeProvider` defaults to `TimeProvider.System`; use `timeProvider.GetUtcNow()` for both `iat`/`exp` on issue, and set `TokenValidationParameters.LifetimeValidator` to compare against it on validate (so the fourth test can simulate issuing in the past without sleeping). `ValidateAccessToken` wraps `ValidateToken` in a `try/catch (SecurityTokenException)` returning `null`.

- [ ] **Step 5: Run tests to verify they pass**

- [ ] **Step 6: Commit**

```bash
git add src/Services/Users/Infrastructure tests/hoanggggf-ecom.UsersTests/JwtTokenServiceTests.cs
git commit -m "feat(users): add SigningKeyProvider and JwtTokenService"
```

---

### Task 5: JWKS endpoint

**Files:**
- Create: `src/Services/Users/Features/IEndpoint.cs`
- Create: `src/Services/Users/Features/Jwks/Endpoint.cs`
- Modify: `src/Services/Users/Program.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/JwksEndpointTests.cs`

**Interfaces:**
- Consumes: `SigningKeyProvider` (Task 4).
- Produces: `GET /.well-known/jwks.json` → `200 { keys: [ { kty, kid, n, e, alg: "RS256", use: "sig" } ] }`. `IEndpoint` identical to `Catalog`'s (`void Map(IEndpointRouteBuilder endpoints)`).

- [ ] **Step 1: Write the failing test**

```csharp
[Test]
public async Task Jwks_exposes_a_key_that_validates_a_token_issued_by_the_same_service(CancellationToken cancellationToken)
{
    using var factory = new UsersFactory(); // see Interfaces of Task 6 for shared factory; for this task, a minimal one suffices
    using var client = factory.CreateClient();

    using var response = await client.GetAsync("/.well-known/jwks.json", cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.OK);
    var jwks = await response.Content.ReadFromJsonAsync<JsonWebKeySet>(cancellationToken);
    jwks!.Keys.ShouldNotBeEmpty();
    jwks.Keys.Single().Alg.ShouldBe("RS256");
}
```

- [ ] **Step 2: Run test to verify it fails**

- [ ] **Step 3: Implement the endpoint**

`endpoints.MapGet("/.well-known/jwks.json", () => ...)`. Build a `Microsoft.IdentityModel.Tokens.JsonWebKeySet` from `RSAParameters` via `JsonWebKeyConverter.ConvertFromRSASecurityKey(new RsaSecurityKey(keyProvider.Key) { KeyId = keyProvider.KeyId })`, return `TypedResults.Json(...)`. Register `builder.Services.AddSingleton(TimeProvider.System)`, `SigningKeyProvider`, and `JwtTokenService` as singletons in `Program.cs` (in that order — `JwtTokenService` resolves `TimeProvider` from DI), map this `IEndpoint` the same unconditional way Catalog maps its endpoints (no `IsDevelopment()` guard — `Users`' public endpoints are meant to be live everywhere).

- [ ] **Step 4: Run test to verify it passes**

- [ ] **Step 5: Commit**

```bash
git add src/Services/Users/Features src/Services/Users/Program.cs tests/hoanggggf-ecom.UsersTests/JwksEndpointTests.cs
git commit -m "feat(users): add JWKS endpoint"
```

---

### Task 6: Register slice

**Files:**
- Create: `src/Services/Users/Features/Auth/Register/{Command,Handler,Validator,Endpoint}.cs`
- Modify: `src/Services/Users/Program.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/RegisterTests.cs`

**Interfaces:**
- Consumes: `User.Register` (Task 2), `UsersDbContext` (Task 3).
- Produces: `POST /api/v1/auth/register`, body `{ email, password }` → `201 { userId }`, or `400 ValidationProblem` (bad input), or `409 ProblemHttpResult` (email already registered). `Command(string? Email, string? Password) : ICommand<RegisteredUser>`, `RegisteredUser(Guid UserId)`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public async Task Register_returns_201_with_a_version_7_user_id(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();

    using var response = await client.PostAsJsonAsync("/api/v1/auth/register",
        new { email = "reader@example.com", password = "correct-horse-battery" }, cancellationToken);

    response.StatusCode.ShouldBe(HttpStatusCode.Created);
    var body = await response.Content.ReadFromJsonAsync<RegisteredUser>(cancellationToken);
    body!.UserId.ShouldNotBe(Guid.Empty);
}

[Test]
public async Task Register_with_an_already_used_email_returns_409_not_500(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register",
        new { email = "dup@example.com", password = "correct-horse-battery" }, cancellationToken);

    using var response = await client.PostAsJsonAsync("/api/v1/auth/register",
        new { email = " DUP@example.com ", password = "another-password" }, cancellationToken);

    response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
}

[Test]
public async Task Register_rejects_a_password_shorter_than_eight_characters(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();

    using var response = await client.PostAsJsonAsync("/api/v1/auth/register",
        new { email = "short@example.com", password = "short" }, cancellationToken);

    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
}
```

Add a shared `UsersFactory` (a `WebApplicationFactory<Program>` subclass spinning up `Testcontainers.PostgreSql` + `Testcontainers.RabbitMq`, mirroring `CatalogFactory` in `tests/hoanggggf-ecom.CatalogTests/CreateBookTests.cs`) in a new `tests/hoanggggf-ecom.UsersTests/UsersFactory.cs` — every HTTP-level test from here on reuses it.

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Implement `UsersFactory`**

Same shape as `CatalogFactory`: starts both containers, sets `ConnectionStrings:users` and `ConnectionStrings:rabbitmq` via `ConfigureAppConfiguration`, `UseEnvironment("Development")`. Also registers one `AdjustableTimeProvider` (Task 4) as a singleton, overriding `Program.cs`'s own `TimeProvider.System` registration, and exposes it as a `Clock` property so a test can move it. Expose a static `CreateAsync(CancellationToken cancellationToken)` that starts the containers and returns the factory (containers must be disposed by the caller or wrapped — follow whichever disposal pattern keeps the test body shortest; an `IAsyncDisposable` wrapper is reasonable). This is the only `CreateAsync` signature — Task 13 moves time via `factory.Clock.UtcNow = ...`, not via a constructor parameter.

- [ ] **Step 4: Implement `Command`, `Validator`, `Handler`, `Endpoint`**

`Validator`: `RuleFor(c => c.Email).NotEmpty().EmailAddress()`, `RuleFor(c => c.Password).NotEmpty().MinimumLength(8)`. `Handler(IDbContextOutbox<UsersDbContext> outbox, IPasswordHasher<User> hasher)`: normalize/trim/lowercase the email *before* hashing the password (so `PasswordHasher<User>.HashPassword` runs on the real password, email normalization happens inside `User.Register` already — Handler just calls `User.Register(command.Email!, hasher.HashPassword(placeholderUserForHasher, command.Password!))`; since `PasswordHasher<T>.HashPassword` only needs a `T` instance for its generic signature and ignores its contents, pass a freshly `User.Register`'d instance or restructure so hashing happens after `Register` and then `SetPasswordHash` is called — pick whichever keeps `Handler` to one obvious read). Catch the unique-index violation via `DbUpdateException` (inspect `.InnerException` for Postgres `23505`) and return a problem the `Endpoint` maps to 409 — do this with a `Results<Created<RegisteredUser>, ValidationProblem, Conflict>` return type on the endpoint's delegate, catching the exception there (mirrors the `RpcException` catch pattern in `Basket`'s `SetItem` `Endpoint.cs`).

- [ ] **Step 5: Run tests to verify they pass**

- [ ] **Step 6: Run `mise run build`, `mise run test`, `mise run format`**

- [ ] **Step 7: Commit**

```bash
git add src/Services/Users tests/hoanggggf-ecom.UsersTests
git commit -m "feat(users): add register endpoint"
```

---

### Task 7: Login slice

**Files:**
- Create: `src/Services/Users/Features/Auth/Login/{Command,Handler,Endpoint}.cs`
- Modify: `src/Services/Users/Program.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/LoginTests.cs`

**Interfaces:**
- Consumes: `UsersDbContext`, `JwtTokenService.IssueAccessToken` (Task 4), `RefreshToken.Issue` (Task 3).
- Produces: `POST /api/v1/auth/login`, body `{ email, password }` → `200 { accessToken, refreshToken, expiresInSeconds: 900 }`, or `401 ProblemHttpResult` (unknown email, wrong password, *or* blocked user — same shape for all three). `Command(string? Email, string? Password) : ICommand<LoginResult>`, `LoginResult(string AccessToken, string RefreshToken, int ExpiresInSeconds)`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public async Task Login_with_correct_credentials_returns_a_token_pair(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "ok@example.com", password = "correct-horse-battery" }, cancellationToken);

    using var response = await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "ok@example.com", password = "correct-horse-battery" }, cancellationToken);

    response.StatusCode.ShouldBe(HttpStatusCode.OK);
    var login = await response.Content.ReadFromJsonAsync<LoginResult>(cancellationToken);
    login!.AccessToken.ShouldNotBeNullOrWhiteSpace();
    login.RefreshToken.ShouldNotBeNullOrWhiteSpace();
}

[Test]
public async Task Login_with_wrong_password_and_login_with_unknown_email_return_the_same_401_shape(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "ok2@example.com", password = "correct-horse-battery" }, cancellationToken);

    using var wrongPassword = await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "ok2@example.com", password = "wrong" }, cancellationToken);
    using var unknownEmail = await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "nobody@example.com", password = "whatever1" }, cancellationToken);

    wrongPassword.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    unknownEmail.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await wrongPassword.Content.ReadAsStringAsync(cancellationToken))
        .ShouldBe(await unknownEmail.Content.ReadAsStringAsync(cancellationToken));
}

[Test]
public async Task Logging_in_a_second_time_invalidates_the_first_refresh_token(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "two@example.com", password = "correct-horse-battery" }, cancellationToken);
    var first = (await (await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "two@example.com", password = "correct-horse-battery" }, cancellationToken))
        .Content.ReadFromJsonAsync<LoginResult>(cancellationToken))!;

    await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "two@example.com", password = "correct-horse-battery" }, cancellationToken);

    using var refreshWithFirst = await client.PostAsJsonAsync("/api/v1/auth/refresh",
        new { refreshToken = first.RefreshToken }, cancellationToken);
    refreshWithFirst.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}
```

(The third test exercises Task 11's endpoint too — acceptable here since it is the test that actually pins the "one live session" requirement end-to-end; Task 11 adds the rest of `/auth/refresh`'s own tests.)

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Implement `Command`, `Handler`, `Endpoint`**

`Handler(IDbContextOutbox<UsersDbContext> outbox, IPasswordHasher<User> hasher, JwtTokenService tokens)`: look up the user by normalized email; if not found, or `IsBlocked`, or `hasher.VerifyHashedPassword(...)` is not `Success`, return a sentinel the `Endpoint` maps to the *same* 401 — do not let the handler distinguish these cases in anything observable (same exception type/message, or a single `LoginFailed` marker result). On success: generate a cryptographically random refresh token value (`RandomNumberGenerator.GetHexString(64)`), hash it (`SHA256.HashData` + hex), delete any existing `RefreshToken` row for this user and insert the new one (enforces one-session at the application layer in addition to the DB unique index from Task 3), issue the access token via `JwtTokenService`.

- [ ] **Step 4: Run tests to verify they pass**

- [ ] **Step 5: Commit**

```bash
git add src/Services/Users tests/hoanggggf-ecom.UsersTests/LoginTests.cs
git commit -m "feat(users): add login endpoint"
```

---

### Task 8: `AddUsersJwtAuthentication` in BuildingBlocks

**Files:**
- Create: `src/BuildingBlocks/Auth/JwtAuthenticationExtensions.cs`
- Modify: `src/BuildingBlocks/BuildingBlocks.csproj` (add `Microsoft.AspNetCore.Authentication.JwtBearer` reference)
- Modify: `src/Services/Users/Program.cs` (consume it, for its own admin endpoints)
- Test: covered by Task 9's endpoint tests (this extension has no meaningful behavior to unit-test in isolation from a real HTTP pipeline).

**Interfaces:**
- Produces: `public static IHostApplicationBuilder AddUsersJwtAuthentication(this IHostApplicationBuilder builder, string jwksUrl, string issuer = "hoanggggf-ecom-users", string audience = "hoanggggf-ecom")` — registers `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)` and `AddAuthorizationBuilder().AddPolicy("admin", p => p.RequireRole("admin"))`.

- [ ] **Step 1: Implement the extension**

```csharp
public static IHostApplicationBuilder AddUsersJwtAuthentication(
    this IHostApplicationBuilder builder, string jwksUrl, string issuer = "hoanggggf-ecom-users", string audience = "hoanggggf-ecom")
{
    builder.Services.AddSingleton(new JwksKeyCache(jwksUrl));
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = issuer,
                ValidAudience = audience,
                RoleClaimType = "role",
                IssuerSigningKeyResolver = (_, _, kid, _) =>
                    builder.Services.BuildServiceProvider().GetRequiredService<JwksKeyCache>().GetKeys(kid)
            };
        });
    builder.Services.AddAuthorizationBuilder().AddPolicy("admin", policy => policy.RequireRole("admin"));
    return builder;
}
```

Build `JwksKeyCache` as the one real algorithm here: constructor takes the JWKS URL and an `HttpClient`; `GetKeys(string? kid)` fetches `GET {jwksUrl}` (via `System.Text.Json` into `JsonWebKeySet`), caches the result in memory with a short TTL (e.g. 5 minutes) or until a requested `kid` is missing, converts matching `JsonWebKey` entries to `IEnumerable<SecurityKey>`, and re-fetches once (not in a loop) if the requested `kid` isn't in the cached set — covers the case where `Users` rotates its key later without each consumer restarting. (No test for this task alone; Task 9 proves it works end-to-end against `Users`' own JWKS endpoint from Task 5.)

- [ ] **Step 2: Add the package reference to `BuildingBlocks.csproj`**

- [ ] **Step 3: Run `mise run build`**

Expected: succeeds (nothing calls this yet, so nothing can fail at runtime — Task 9 is the real test).

- [ ] **Step 4: Commit**

```bash
git add src/BuildingBlocks
git commit -m "feat(building-blocks): add AddUsersJwtAuthentication"
```

---

### Task 9: Admin — SetRole, wiring `Users`' own JWT authorization

**Files:**
- Create: `src/Services/Users/Features/Admin/SetRole/{Command,Handler,Endpoint}.cs`
- Create: `src/Contracts/IntegrationEvents/Events/UserRoleChanged.cs`
- Modify: `src/Services/Users/Program.cs` (call `AddUsersJwtAuthentication`, pointed at its own JWKS; map this endpoint with `.RequireAuthorization("admin")`)
- Test: `tests/hoanggggf-ecom.UsersTests/SetRoleTests.cs`

**Interfaces:**
- Consumes: `AddUsersJwtAuthentication` (Task 8), `JwtTokenService` (Task 4), `UsersDbContext` (Task 3).
- Produces: `POST /api/v1/users/{userId}/role`, body `{ role: "admin" | "shopper" }`, `[admin policy]` → `204`, or `401`/`403`. `UserRoleChanged(Guid UserId, string Role)` event, published via outbox in the same transaction as the role change.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public async Task Anonymous_request_is_rejected(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();

    using var response = await client.PostAsJsonAsync($"/api/v1/users/{Guid.NewGuid()}/role", new { role = "admin" }, cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}

[Test]
public async Task A_shopper_token_cannot_set_roles(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    var (_, accessToken) = await RegisterAndLoginAsync(client, "shopper@example.com", cancellationToken);
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

    using var response = await client.PostAsJsonAsync($"/api/v1/users/{Guid.NewGuid()}/role", new { role = "admin" }, cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
}

[Test]
public async Task An_expired_admin_token_is_rejected_even_with_a_valid_signature(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    var expiredAdminToken = factory.IssueExpiredAdminTokenForTest(); // test-only seam, see Step 3
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expiredAdminToken);

    using var response = await client.PostAsJsonAsync($"/api/v1/users/{Guid.NewGuid()}/role", new { role = "admin" }, cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}

[Test]
public async Task An_admin_token_can_promote_a_user_and_the_event_is_published(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    var (userId, _) = await RegisterAndLoginAsync(client, "promotee@example.com", cancellationToken);
    var adminToken = factory.IssueAdminTokenForTest(); // test-only seam
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

    var session = await factory.Services.TrackActivity().ExecuteAndWaitAsync(async _ =>
    {
        using var response = await client.PostAsJsonAsync($"/api/v1/users/{userId}/role", new { role = "admin" }, cancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    });

    var published = session.FindSingleTrackedMessageOfType<UserRoleChanged>(MessageEventType.Sent);
    published.UserId.ShouldBe(userId);
    published.Role.ShouldBe("admin");
}
```

`TrackActivity`/`ExecuteAndWaitAsync`/`FindSingleTrackedMessageOfType` are Wolverine's own testing API (`Wolverine.Tracking` namespace, `WolverineHostTrackingByServiceProviderExtensions.TrackActivity(IServiceProvider)` → `TrackedSessionConfiguration.ExecuteAndWaitAsync(Func<IMessageContext, Task>)` → `Task<ITrackedSession>`), verified against the installed `WolverineFx 6.65.1` package during planning — not something this repo has used before, so don't assume a matching example exists elsewhere; this is the first one.

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Add test-only helpers to `UsersFactory`**

`IssueAdminTokenForTest()`: resolve `JwtTokenService` from the factory's `Services` and call `IssueAccessToken(UserId.New(), UserRole.Admin)`. `IssueExpiredAdminTokenForTest()`: resolve the factory's `SigningKeyProvider` from `Services`, construct a one-off `new JwtTokenService(signingKeyProvider, new AdjustableTimeProvider { UtcNow = DateTimeOffset.UtcNow.AddHours(-1) })` (the same `AdjustableTimeProvider` from Task 4), and call `IssueAccessToken` on it — sharing the real `SigningKeyProvider` means the signature still validates against the app's own JWKS, only the timestamps are backdated. Add a small `RegisterAndLoginAsync(HttpClient, string email, CancellationToken)` helper returning `(Guid UserId, string AccessToken)` used by every test from here on that needs an authenticated caller.

- [ ] **Step 4: Implement `Command`, `Handler`, `Endpoint`, `UserRoleChanged`**

`UserRoleChanged(Guid UserId, string Role)` in `src/Contracts/IntegrationEvents/Events` (same shape as `BookUpdated`/`BookCreated`: a plain `sealed record`). `Handler(IDbContextOutbox<UsersDbContext> outbox)` loads the `User`, calls `ChangeRole`, publishes `UserRoleChanged`, saves and flushes (mirror `CreateBook.Handler`). `Program.cs`: call `builder.AddUsersJwtAuthentication(jwksUrl: "http://localhost/.well-known/jwks.json")` for now (the AppHost task wires the real same-process URL; a same-process loopback is correct since `Users` validates its own tokens) and `app.UseAuthentication(); app.UseAuthorization();` before endpoint mapping; the `SetRole` endpoint's `.MapPost(...)` chains `.RequireAuthorization("admin")`.

- [ ] **Step 5: Run tests to verify they pass**

- [ ] **Step 6: Commit**

```bash
git add src/Services/Users src/Contracts/IntegrationEvents/Events/UserRoleChanged.cs tests/hoanggggf-ecom.UsersTests
git commit -m "feat(users): wire JWT authorization and add admin role endpoint"
```

---

### Task 10: Admin — Block / Unblock

**Files:**
- Create: `src/Services/Users/Features/Admin/BlockUser/{Command,Handler,Endpoint}.cs`
- Create: `src/Services/Users/Features/Admin/UnblockUser/{Command,Handler,Endpoint}.cs`
- Create: `src/Contracts/IntegrationEvents/Events/UserBlocked.cs`, `UserUnblocked.cs`
- Modify: `src/Services/Users/Program.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/BlockUserTests.cs`

**Interfaces:**
- Consumes: same admin-authorization wiring as Task 9.
- Produces: `POST /api/v1/users/{userId}/block` and `/unblock`, `[admin policy]` → `204`. `UserBlocked(Guid UserId)`, `UserUnblocked(Guid UserId)` events.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public async Task Non_admin_cannot_block(CancellationToken cancellationToken) { /* mirrors SetRoleTests' shopper-403 test, against /block */ }

[Test]
public async Task Admin_blocks_a_user_and_the_event_is_published(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    var (userId, _) = await RegisterAndLoginAsync(client, "blockme@example.com", cancellationToken);
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.IssueAdminTokenForTest());

    var session = await factory.Services.TrackActivity().ExecuteAndWaitAsync(async _ =>
    {
        using var response = await client.PostAsync($"/api/v1/users/{userId}/block", null, cancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    });

    session.FindSingleTrackedMessageOfType<UserBlocked>(MessageEventType.Sent).UserId.ShouldBe(userId);
}

[Test]
public async Task A_blocked_user_cannot_log_in(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    var (userId, _) = await RegisterAndLoginAsync(client, "blocked@example.com", cancellationToken);
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.IssueAdminTokenForTest());
    await client.PostAsync($"/api/v1/users/{userId}/block", null, cancellationToken);
    client.DefaultRequestHeaders.Authorization = null;

    using var response = await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "blocked@example.com", password = "correct-horse-battery" }, cancellationToken);

    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}
```

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Implement `UserBlocked`, `UserUnblocked`, the two slices**

Same shape as Task 9's `SetRole`; `Handler` calls `User.Block()`/`Unblock()`.

- [ ] **Step 4: Run tests to verify they pass**

- [ ] **Step 5: Commit**

```bash
git add src/Services/Users src/Contracts/IntegrationEvents/Events tests/hoanggggf-ecom.UsersTests/BlockUserTests.cs
git commit -m "feat(users): add block/unblock endpoints"
```

---

### Task 11: Refresh (rotation + block/role re-check)

**Files:**
- Create: `src/Services/Users/Features/Auth/Refresh/{Command,Handler,Endpoint}.cs`
- Modify: `src/Services/Users/Program.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/RefreshTests.cs`

**Interfaces:**
- Consumes: `RefreshToken` (Task 3), `JwtTokenService` (Task 4).
- Produces: `POST /api/v1/auth/refresh`, body `{ refreshToken }` → `200 { accessToken, refreshToken, expiresInSeconds }` or `401`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public async Task Refresh_issues_a_new_pair_and_invalidates_the_old_refresh_token(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "r@example.com", password = "correct-horse-battery" }, cancellationToken);
    var login = (await (await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "r@example.com", password = "correct-horse-battery" }, cancellationToken))
        .Content.ReadFromJsonAsync<LoginResult>(cancellationToken))!;

    using var refreshed = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken }, cancellationToken);
    refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
    var newPair = (await refreshed.Content.ReadFromJsonAsync<LoginResult>(cancellationToken))!;
    newPair.RefreshToken.ShouldNotBe(login.RefreshToken);

    using var replay = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken }, cancellationToken);
    replay.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}

[Test]
public async Task Refresh_rejects_a_blocked_users_token_even_before_the_access_token_would_have_expired(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "br@example.com", password = "correct-horse-battery" }, cancellationToken);
    var login = (await (await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "br@example.com", password = "correct-horse-battery" }, cancellationToken))
        .Content.ReadFromJsonAsync<LoginResult>(cancellationToken))!;
    var userId = Guid.Parse(new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken)
        .Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.IssueAdminTokenForTest());
    await client.PostAsync($"/api/v1/users/{userId}/block", null, cancellationToken);
    client.DefaultRequestHeaders.Authorization = null;

    using var response = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken }, cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}

[Test]
public async Task Refresh_with_an_unknown_token_returns_401(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();

    using var response = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = "not-a-real-token" }, cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}
```

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Implement `Command`, `Handler`, `Endpoint`**

`Handler(IDbContextOutbox<UsersDbContext> outbox, JwtTokenService tokens)`: hash the incoming token, look up the matching non-revoked, non-expired `RefreshToken` row and its `User`; if missing, or `user.IsBlocked`, return the same 401-mapped failure as Login. Otherwise: delete the old row, insert a new `RefreshToken.Issue(...)` with a freshly generated value (same generation as Login), issue a new access token using the user's **current** `Role` (re-read from the DB, not from the old token), save.

- [ ] **Step 4: Run tests to verify they pass**

- [ ] **Step 5: Commit**

```bash
git add src/Services/Users tests/hoanggggf-ecom.UsersTests/RefreshTests.cs
git commit -m "feat(users): add refresh endpoint with rotation and revocation check"
```

---

### Task 12: Logout

**Files:**
- Create: `src/Services/Users/Features/Auth/Logout/{Command,Handler,Endpoint}.cs`
- Modify: `src/Services/Users/Program.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/LogoutTests.cs`

**Interfaces:**
- Consumes: `RefreshToken` (Task 3).
- Produces: `POST /api/v1/auth/logout`, body `{ refreshToken }` → `204` (always, even for an unknown token — logout is idempotent, not an oracle for "does this token exist").

- [ ] **Step 1: Write the failing test**

```csharp
[Test]
public async Task Logout_revokes_the_refresh_token_and_a_later_refresh_attempt_fails(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "lo@example.com", password = "correct-horse-battery" }, cancellationToken);
    var login = (await (await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "lo@example.com", password = "correct-horse-battery" }, cancellationToken))
        .Content.ReadFromJsonAsync<LoginResult>(cancellationToken))!;

    using var logout = await client.PostAsJsonAsync("/api/v1/auth/logout", new { refreshToken = login.RefreshToken }, cancellationToken);
    logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);

    using var refreshAfterLogout = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken }, cancellationToken);
    refreshAfterLogout.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}

[Test]
public async Task Logout_with_an_unknown_token_still_returns_204(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();

    using var response = await client.PostAsJsonAsync("/api/v1/auth/logout", new { refreshToken = "garbage" }, cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
}
```

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Implement**

`Handler`: hash the token, delete the matching `RefreshToken` row if one exists; no-op otherwise. No event needed — logout is a `Users`-local concern, not something Basket/Catalog care about.

- [ ] **Step 4: Run tests to verify they pass**

- [ ] **Step 5: Commit**

```bash
git add src/Services/Users tests/hoanggggf-ecom.UsersTests/LogoutTests.cs
git commit -m "feat(users): add logout endpoint"
```

---

### Task 13: Forgot password (OTP) and reset password

**Files:**
- Create: `src/Services/Users/Features/Auth/ForgotPassword/{Command,Handler,Validator,Endpoint}.cs`
- Create: `src/Services/Users/Features/Auth/ResetPassword/{Command,Handler,Validator,Endpoint}.cs`
- Create: `src/Services/Users/Infrastructure/ITestOtpSink.cs` (plus a no-op `NullTestOtpSink` implementation)
- Create: `src/Contracts/IntegrationEvents/Events/PasswordResetRequested.cs`
- Modify: `src/Services/Users/Program.cs`
- Test: `tests/hoanggggf-ecom.UsersTests/ForgotPasswordResetPasswordTests.cs`

**Interfaces:**
- Consumes: `PasswordResetOtp` (Task 3), `TimeProvider` (registered in Task 5).
- Produces: `POST /api/v1/auth/forgot-password`, body `{ email }` → always `202` (no body, no leak). `POST /api/v1/auth/reset-password`, body `{ email, otp, newPassword }` → `200`/`400`. `PasswordResetRequested(Guid UserId, string Email, string Otp)` event. `ITestOtpSink` with `void Record(string email, string otp)`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public async Task ForgotPassword_always_returns_202_known_or_unknown_email(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "fp@example.com", password = "correct-horse-battery" }, cancellationToken);

    using var known = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = "fp@example.com" }, cancellationToken);
    using var unknown = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = "nobody@example.com" }, cancellationToken);

    known.StatusCode.ShouldBe(HttpStatusCode.Accepted);
    unknown.StatusCode.ShouldBe(HttpStatusCode.Accepted);
}

[Test]
public async Task Reset_with_the_correct_otp_changes_the_password_and_revokes_the_session(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "reset@example.com", password = "correct-horse-battery" }, cancellationToken);
    await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "reset@example.com", password = "correct-horse-battery" }, cancellationToken);
    await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = "reset@example.com" }, cancellationToken);
    var otp = factory.ReadLastIssuedOtpForTest("reset@example.com"); // test-only seam, see Step 3

    using var reset = await client.PostAsJsonAsync("/api/v1/auth/reset-password",
        new { email = "reset@example.com", otp, newPassword = "a-new-password-1" }, cancellationToken);
    reset.StatusCode.ShouldBe(HttpStatusCode.OK);

    using var oldPasswordLogin = await client.PostAsJsonAsync("/api/v1/auth/login",
        new { email = "reset@example.com", password = "correct-horse-battery" }, cancellationToken);
    oldPasswordLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}

[Test]
public async Task Reset_fails_after_five_wrong_attempts_even_if_the_sixth_is_correct(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "lockout@example.com", password = "correct-horse-battery" }, cancellationToken);
    await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = "lockout@example.com" }, cancellationToken);
    var otp = factory.ReadLastIssuedOtpForTest("lockout@example.com");

    for (var attempt = 0; attempt < 5; attempt++)
    {
        await client.PostAsJsonAsync("/api/v1/auth/reset-password",
            new { email = "lockout@example.com", otp = "000000", newPassword = "irrelevant1" }, cancellationToken);
    }

    using var response = await client.PostAsJsonAsync("/api/v1/auth/reset-password",
        new { email = "lockout@example.com", otp, newPassword = "irrelevant1" }, cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
}

[Test]
public async Task Reset_fails_once_the_otp_has_expired(CancellationToken cancellationToken)
{
    using var factory = await UsersFactory.CreateAsync(cancellationToken);
    using var client = factory.CreateClient();
    await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "expired@example.com", password = "correct-horse-battery" }, cancellationToken);
    await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = "expired@example.com" }, cancellationToken);
    var otp = factory.ReadLastIssuedOtpForTest("expired@example.com");
    factory.Clock.UtcNow = factory.Clock.UtcNow.AddMinutes(11); // the OTP's 10-minute window has now passed

    using var response = await client.PostAsJsonAsync("/api/v1/auth/reset-password",
        new { email = "expired@example.com", otp, newPassword = "irrelevant1" }, cancellationToken);
    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
}
```

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Add test-only seams to `UsersFactory`**

`ReadLastIssuedOtpForTest(string email)`: since the handler only stores the OTP's hash, have `ForgotPassword.Handler` also call an injected `ITestOtpSink` (a one-method interface, `void Record(string email, string otp)`) right after generating the raw code. Register a real, capturing `ITestOtpSink` singleton only inside `UsersFactory`'s `ConfigureTestServices`; `Program.cs`'s own composition registers a no-op implementation, so production code never depends on test code. `ReadLastIssuedOtpForTest` reads the last value that sink captured for the given email.

- [ ] **Step 4: Implement `PasswordResetRequested`, both slices**

`ForgotPassword.Handler(IDbContextOutbox<UsersDbContext> outbox, TimeProvider timeProvider, ITestOtpSink otpSink)`: look up user by normalized email; if found, generate a 6-digit numeric OTP (`Random.Shared.Next(0, 1_000_000).ToString("D6")`), call `otpSink.Record(user.Email, otp)`, hash it, `PasswordResetOtp.Issue(user.Id, hash, timeProvider.GetUtcNow().AddMinutes(10))`, publish `PasswordResetRequested(user.Id.Value, user.Email, otp)` via outbox, save. If not found, do nothing and still return 202. `ResetPassword.Handler(IDbContextOutbox<UsersDbContext> outbox, TimeProvider timeProvider)`: look up the latest non-used `PasswordResetOtp` for the user; if missing, or `timeProvider.GetUtcNow() > otp.ExpiresAt`, or already at 5 attempts, call `RecordFailedAttempt()` (if a row exists) and return the 400; if the hash doesn't match, same. On match: `MarkUsed()`, `user.SetPasswordHash(hasher.HashPassword(...))`, delete the user's `RefreshToken` row (force re-login everywhere, per the design doc), save. Register the real `TimeProvider.System` and a no-op `ITestOtpSink` in `Program.cs`.

- [ ] **Step 5: Run tests to verify they pass**

- [ ] **Step 6: Run `mise run build`, `mise run test`, `mise run format`, `mise run docs-check`**

- [ ] **Step 7: Commit**

```bash
git add src/Services/Users src/Contracts/IntegrationEvents/Events/PasswordResetRequested.cs tests/hoanggggf-ecom.UsersTests docs/events.md
git commit -m "feat(users): add forgot-password and reset-password endpoints"
```

Note: `docs/events.md` must list `PasswordResetRequested` (and `UserBlocked`/`UserUnblocked`/`UserRoleChanged` from Tasks 9-10) — `mise run docs-check`'s "every integration event type appears in docs/events.md" rule enforces this; add all four in this task's commit since this is the first point all of them exist together.

---

### Task 14: `IUserRevocationCache` and its two implementations

**Files:**
- Create: `src/BuildingBlocks/Auth/IUserRevocationCache.cs`
- Create: `src/BuildingBlocks/Auth/InMemoryUserRevocationCache.cs`
- Create: `src/BuildingBlocks/Auth/RedisUserRevocationCache.cs`
- Modify: `src/BuildingBlocks/BuildingBlocks.csproj` (add `StackExchange.Redis` — check whether `Aspire.StackExchange.Redis` already brings the client transitively; if not, add `StackExchange.Redis` directly and pin it in `Directory.Packages.props`)
- Create: `tests/hoanggggf-ecom.BuildingBlocksTests/hoanggggf-ecom.BuildingBlocksTests.csproj`
- Test: `tests/hoanggggf-ecom.BuildingBlocksTests/InMemoryUserRevocationCacheTests.cs`, `RedisUserRevocationCacheTests.cs`

**Interfaces:**
- Produces: `IUserRevocationCache` with `Task MarkBlockedAsync(Guid userId, CancellationToken ct)`, `Task MarkUnblockedAsync(Guid userId, CancellationToken ct)`, `Task SetRoleAsync(Guid userId, string role, CancellationToken ct)`, `Task<bool> IsBlockedAsync(Guid userId, CancellationToken ct)`, `Task<string?> GetOverriddenRoleAsync(Guid userId, CancellationToken ct)` (returns the last role an event reported, or `null` if none seen — "no override" means "trust the JWT's own `role` claim").

- [ ] **Step 1: Write the failing tests**

```csharp
// InMemoryUserRevocationCacheTests.cs
[Test]
public async Task Block_then_unblock_round_trips(CancellationToken cancellationToken)
{
    var cache = new InMemoryUserRevocationCache();
    var userId = Guid.NewGuid();

    await cache.MarkBlockedAsync(userId, cancellationToken);
    (await cache.IsBlockedAsync(userId, cancellationToken)).ShouldBeTrue();

    await cache.MarkUnblockedAsync(userId, cancellationToken);
    (await cache.IsBlockedAsync(userId, cancellationToken)).ShouldBeFalse();
}

[Test]
public async Task Unknown_user_is_not_blocked_and_has_no_role_override(CancellationToken cancellationToken)
{
    var cache = new InMemoryUserRevocationCache();
    (await cache.IsBlockedAsync(Guid.NewGuid(), cancellationToken)).ShouldBeFalse();
    (await cache.GetOverriddenRoleAsync(Guid.NewGuid(), cancellationToken)).ShouldBeNull();
}

// RedisUserRevocationCacheTests.cs — mirror BasketTests' RedisBuilder("redis:7-alpine") pattern
[Test]
public async Task Block_then_unblock_round_trips_through_redis(CancellationToken cancellationToken)
{
    await using var redis = new RedisBuilder("redis:7-alpine").Build();
    await redis.StartAsync(cancellationToken);
    await using var connection = await ConnectionMultiplexer.ConnectAsync(redis.GetConnectionString()).WaitAsync(cancellationToken);
    var cache = new RedisUserRevocationCache(connection);
    var userId = Guid.NewGuid();

    await cache.MarkBlockedAsync(userId, cancellationToken);
    (await cache.IsBlockedAsync(userId, cancellationToken)).ShouldBeTrue();
    await cache.MarkUnblockedAsync(userId, cancellationToken);
    (await cache.IsBlockedAsync(userId, cancellationToken)).ShouldBeFalse();
}

[Test]
public async Task SetRole_is_readable_back_through_redis(CancellationToken cancellationToken)
{
    await using var redis = new RedisBuilder("redis:7-alpine").Build();
    await redis.StartAsync(cancellationToken);
    await using var connection = await ConnectionMultiplexer.ConnectAsync(redis.GetConnectionString()).WaitAsync(cancellationToken);
    var cache = new RedisUserRevocationCache(connection);
    var userId = Guid.NewGuid();

    await cache.SetRoleAsync(userId, "admin", cancellationToken);
    (await cache.GetOverriddenRoleAsync(userId, cancellationToken)).ShouldBe("admin");
}
```

- [ ] **Step 2: Create the test project and run tests to verify they fail**

Mirror `tests/hoanggggf-ecom.BasketTests/hoanggggf-ecom.BasketTests.csproj`'s shape (`Testcontainers.Redis`, `Shouldly`, `TUnit`), referencing `../../src/BuildingBlocks/BuildingBlocks.csproj`.

- [ ] **Step 3: Implement `IUserRevocationCache`, `InMemoryUserRevocationCache`**

`InMemoryUserRevocationCache`: two `ConcurrentDictionary<Guid, ...>` fields (blocked set, role overrides), no expiry (an unblock/role-change event is what clears an entry, not time).

- [ ] **Step 4: Implement `RedisUserRevocationCache`**

`RedisUserRevocationCache(IConnectionMultiplexer redis)`. Key scheme mirrors `RedisBasketStore`'s bracket-hashtag style: `{users}:blocked:{userId:N}` (a string set to `"1"` with no TTL, deleted on unblock) and `{users}:role:{userId:N}` (a string holding the role name, overwritten on each `UserRoleChanged`).

- [ ] **Step 5: Run tests to verify they pass**

- [ ] **Step 6: Commit**

```bash
git add src/BuildingBlocks tests/hoanggggf-ecom.BuildingBlocksTests Directory.Packages.props
git commit -m "feat(building-blocks): add IUserRevocationCache with in-memory and Redis implementations"
```

---

### Task 15: `UserRevocationCacheEventHandlers`

**Files:**
- Create: `src/BuildingBlocks/Auth/UserRevocationCacheEventHandlers.cs`
- Test: `tests/hoanggggf-ecom.BuildingBlocksTests/UserRevocationCacheEventHandlersTests.cs`

**Interfaces:**
- Consumes: `IUserRevocationCache` (Task 14), `UserBlocked`/`UserUnblocked`/`UserRoleChanged` (Tasks 9-10).
- Produces: a Wolverine-discoverable handler class any service can `options.Discovery.IncludeType<UserRevocationCacheEventHandlers>()` (same pattern Basket already uses for `BookUpdatedHandler`).

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public async Task Handling_UserBlocked_marks_the_cache_blocked(CancellationToken cancellationToken)
{
    var cache = new InMemoryUserRevocationCache();
    var handlers = new UserRevocationCacheEventHandlers(cache);
    var userId = Guid.NewGuid();

    await handlers.HandleAsync(new UserBlocked(userId), cancellationToken);

    (await cache.IsBlockedAsync(userId, cancellationToken)).ShouldBeTrue();
}

[Test]
public async Task Handling_UserUnblocked_clears_it(CancellationToken cancellationToken)
{
    var cache = new InMemoryUserRevocationCache();
    var handlers = new UserRevocationCacheEventHandlers(cache);
    var userId = Guid.NewGuid();
    await cache.MarkBlockedAsync(userId, cancellationToken);

    await handlers.HandleAsync(new UserUnblocked(userId), cancellationToken);

    (await cache.IsBlockedAsync(userId, cancellationToken)).ShouldBeFalse();
}

[Test]
public async Task Handling_UserRoleChanged_stores_the_new_role(CancellationToken cancellationToken)
{
    var cache = new InMemoryUserRevocationCache();
    var handlers = new UserRevocationCacheEventHandlers(cache);
    var userId = Guid.NewGuid();

    await handlers.HandleAsync(new UserRoleChanged(userId, "admin"), cancellationToken);

    (await cache.GetOverriddenRoleAsync(userId, cancellationToken)).ShouldBe("admin");
}
```

- [ ] **Step 2: Run tests to verify they fail**

- [ ] **Step 3: Implement**

```csharp
public sealed class UserRevocationCacheEventHandlers(IUserRevocationCache cache)
{
    public Task HandleAsync(UserBlocked message, CancellationToken cancellationToken) =>
        cache.MarkBlockedAsync(message.UserId, cancellationToken);

    public Task HandleAsync(UserUnblocked message, CancellationToken cancellationToken) =>
        cache.MarkUnblockedAsync(message.UserId, cancellationToken);

    public Task HandleAsync(UserRoleChanged message, CancellationToken cancellationToken) =>
        cache.SetRoleAsync(message.UserId, message.Role, cancellationToken);
}
```

(Mirror `BookUpdatedHandler`'s `HandleAsync` naming convention exactly, so Wolverine's conventional method-name discovery — already relied on elsewhere in this repo — finds all three.)

- [ ] **Step 4: Run tests to verify they pass**

- [ ] **Step 5: Run `mise run build`, `mise run test`, `mise run format`, `mise run docs-check`**

- [ ] **Step 6: Commit**

```bash
git add src/BuildingBlocks tests/hoanggggf-ecom.BuildingBlocksTests/UserRevocationCacheEventHandlersTests.cs
git commit -m "feat(building-blocks): add UserRevocationCacheEventHandlers"
```

---

### Task 16: Wire `Users` into Wolverine/RabbitMQ and the AppHost

**Files:**
- Modify: `src/Services/Users/Program.cs` (add `UseWolverine` with PostgreSQL outbox + RabbitMQ publishing for the 4 events, mirroring Catalog's `Program.cs`)
- Modify: `src/Aspire/AppHost/Program.cs` (register `users-api`: own `users` Postgres database, HTTP port, RabbitMQ reference)
- Test: none new — this is infrastructure wiring proven by re-running every existing `UsersTests` test against the now-complete `Program.cs`, plus a manual smoke check.

**Interfaces:**
- Consumes: everything from Tasks 1-15.
- Produces: `Users` runnable end-to-end via `mise run run` alongside Catalog/Basket, with its own database.

- [ ] **Step 1: Finish `Users/Program.cs`'s Wolverine block**

Mirror Catalog's `Program.cs` `UseWolverine` block exactly in shape: `options.Discovery.DisableConventionalDiscovery()`, `PersistMessagesWithPostgresqlUsingNamedConnection("users", "wolverine")`, `UseEntityFrameworkCoreTransactions()`, `UseRabbitMqUsingNamedConnection("rabbitmq").AutoProvision()`, and `PublishMessage<T>().ToRabbitExchange(...).UseDurableOutbox()` for each of `UserBlocked`, `UserUnblocked`, `UserRoleChanged`, `PasswordResetRequested` (one exchange per event type, same convention as `BookCreated`/`BookUpdated`). Add `AddDbContextPool<UsersDbContext>` reading `ConnectionStrings:users`, matching Catalog's `AddDbContextPool<CatalogDbContext>` call exactly. Add the `IsDevelopment()`-guarded `EnsureCreated`-equivalent raw-SQL block for the three tables (mirror Catalog's `CREATE TABLE IF NOT EXISTS` block, adapted to this task's three `snake_case` tables and their columns from Task 3).

- [ ] **Step 2: Seed the first admin**

Inside the same `IsDevelopment()` block (after table creation): if `Users` table has zero rows with `role = 1` (admin), insert one from `builder.Configuration["SeedAdmin:Email"]` / `["SeedAdmin:Password"]` (throw `InvalidOperationException` if either is missing, mirroring `CatalogPriceClient`'s pattern for a missing required config value) via `User.Register` + `IPasswordHasher<User>.HashPassword` + `ChangeRole(UserRole.Admin)`.

- [ ] **Step 3: Register `users-api` in the AppHost**

`AddPostgres("postgres")` returns `IResourceBuilder<PostgresServerResource>`; the current line, `var database = builder.AddPostgres("postgres").AddDatabase("catalog");`, discards that server builder after one chained `.AddDatabase` call, so `database` actually holds the *catalog database* resource, not the server. To add a second database to the same PostgreSQL server (one process, one database per service — `AGENTS.md`), capture the server builder first and call `.AddDatabase` on it twice. Replace that line with:

```csharp
var postgres = builder.AddPostgres("postgres");
var database = postgres.AddDatabase("catalog");
var usersDb = postgres.AddDatabase("users");
```

Then add:

```csharp
var usersSeedAdminPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

var users = builder.AddDotnetProject("users-api", "../../Services/Users/Users.csproj")
    .WithHttpEndpoint(env: "ASPNETCORE_HTTP_PORTS")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("SeedAdmin__Email", "admin@hoanggggf-ecom.local")
    .WithEnvironment("SeedAdmin__Password", usersSeedAdminPassword)
    .WithReference(usersDb)
    .WithReference(rabbit)
    .WaitFor(usersDb)
    .WaitFor(rabbit);
```

- [ ] **Step 4: Run `mise run build` and `mise run test`**

Expected: everything from Tasks 1-15 still passes.

- [ ] **Step 5: Run `mise run format` and `mise run docs-check`**

- [ ] **Step 6: Commit**

```bash
git add src/Services/Users/Program.cs src/Aspire/AppHost/Program.cs
git commit -m "feat(users): wire outbox, RabbitMQ, admin seeding, and AppHost registration"
```

---

### Task 17: Final verification

- [ ] **Step 1: Run `mise run build`** — expected: 0 warnings, 0 errors.
- [ ] **Step 2: Run `mise run test`** — expected: every `UsersTests` and `BuildingBlocksTests` test passes, plus all pre-existing tests still pass (no regression in `ArchTests`/`BasketTests`/`CatalogTests`).
- [ ] **Step 3: Run `mise run format`** — expected: no diff.
- [ ] **Step 4: Run `mise run docs-check`** — expected: OK, and the "every service with code has tests" and "every integration event appears in `docs/events.md`" criteria both now count `Users`.
- [ ] **Step 5: Update `docs/progress.md`** with this plan's outcome and the real command output from Steps 1-4 (`.agents/rules/docs-sync.md`'s standing rule, and the pattern already established in that file's Phase 0 entry).
- [ ] **Step 6: Commit**

```bash
git add docs/progress.md
git commit -m "docs(progress): record Users service plan completion"
```

---

## What this plan deliberately does not do

Per the ADR and design doc: it does not touch Basket or Catalog's `Program.cs` to actually require authentication (that is `AddUsersJwtAuthentication` + the ownership/role checks in two follow-up plans, once this one is reviewed), does not send the OTP email (Notification has no code yet — see `docs/roadmap.md` Phase 8's reminder), and does not add RS256 key rotation (explicitly out of scope per ADR-003).
