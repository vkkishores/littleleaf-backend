# LittleLeaf Backend

ASP.NET Core Web API for the LittleLeaf community book rental platform.

## Stack

- .NET 8 / ASP.NET Core Web API
- PostgreSQL 16 (Docker, host port `5435`)
- API container on host port `8080`
- Dapper + Npgsql (no Entity Framework)
- JWT auth after Google ID token validation
- Domain-Driven Design project layout

## Projects

| Project | Role |
|---------|------|
| `LittleLeaf.API` | Controllers, middleware, Swagger |
| `LittleLeaf.Application` | Use cases, DTOs, repository interfaces |
| `LittleLeaf.Domain` | Entities, enums, rental rules |
| `LittleLeaf.Infrastructure` | Dapper repos, auth, file storage, SQL schema |

## Quick start (Docker – recommended)

Starts **Postgres + API** together:

```bash
docker compose up --build
```

- Swagger: http://localhost:8080/swagger
- Postgres on host: `localhost:5435`
- Frontend env: `NEXT_PUBLIC_API_BASE_URL=http://localhost:8080`

Detached mode:

```bash
docker compose up --build -d
```

Stop:

```bash
docker compose down
```

## Local development (API on host)

1. Start only the database:

```bash
docker compose up -d postgres
```

2. Run the API with .NET:

```bash
dotnet run --project src/LittleLeaf.API
```

Uses `appsettings.json` (`Host=localhost;Port=5435`) and listens on http://localhost:5036 (see launchSettings).

### Configure

Edit `src/LittleLeaf.API/appsettings.json` or use env vars / compose `environment`:

- `ConnectionStrings:Default` (`ConnectionStrings__Default`)
- `Jwt:Key` (`Jwt__Key`) — required, minimum 32 bytes; default dev key is rejected in `Production`
- `Google:ClientId` (`Google__ClientId`) — your Google OAuth web client ID
- `Google:BypassValidation` (`Google__BypassValidation`) — `false` by default in `appsettings.json` and always ignored in `Production` (`true` only in `appsettings.Development.json` / local Docker dev)

- `Service:ApiKey` (`Service__ApiKey`) — required, minimum 32 bytes; shared secret for the Next.js BFF. The dev placeholder is rejected in `Production`.
- `Jwt:ExpiryMinutes` — `60` by default.
- `Cors:Origins` — empty by default. Only `appsettings.Development.json` allows `http://localhost:3000`.

### Authentication & Security

### Authentication & Security

Every `/api/*` request needs two headers:

- `X-Internal-Api-Key: <Service:ApiKey>` — server-only key for the Next.js BFF. Missing or wrong key returns `401` with code `SERVICE_KEY_REQUIRED`. `OPTIONS` requests are exempt.
- `Authorization: Bearer <accessToken>` — the user JWT from `POST /api/auth/google`, enforced by a global `FallbackPolicy`. Exempt: `POST /api/auth/google` and `POST /api/auth/login` (they need only the service key).

Other rules:

- Admin endpoints (`POST /api/communities`, `GET /api/dashboard/admin`) additionally require role `ADMIN`.
- `GET /health` is anonymous (no headers needed).
- `POST /api/auth/google` and `/login` are rate-limited to 20 requests per minute per client IP (`429` when exceeded).
- Browsers do not call this API directly. The Next.js BFF calls it server-side.

### Dev auth (local only)

When `Google:BypassValidation` is `true`, you can exchange a fake token:

```http
POST /api/auth/google
Content-Type: application/json

{ "idToken": "dev:google-sub-1:reader@gmail.com:Reader:One" }
```

Use the returned `accessToken` as `Authorization: Bearer …`.

### Frontend handoff

The Next.js app at `D:\WorkLocation\littleleaf` should:

1. Obtain Google `id_token` from Auth.js
2. `POST /api/auth/google` with `{ "idToken": "..." }`
3. Store the API JWT and send it on subsequent requests
4. Point `NEXT_PUBLIC_API_BASE_URL` at `http://localhost:8080` (Docker) or `http://localhost:5036` (host-run API)

## Main endpoints

- Auth: `POST /api/auth/google`
- Users: `GET/PUT /api/users/me`, addresses under `/api/users/me/addresses`
- Communities: `GET /api/communities`, `GET /api/communities/{id}`, `POST /api/communities` (Admin only)
- Books / Listings / Discovery / Rentals / Payments / Notifications / Dashboards as in the BRD

## Promoting an Admin

There is no public admin signup. Google auth always creates `USER`. Promote an existing account in Postgres:

```sql
UPDATE users SET role = 'ADMIN', updated_at = NOW()
WHERE LOWER(email) = LOWER('you@example.com');
```

Then sign in again so the JWT includes role `ADMIN`. The seed script already promotes `vkkishore.s@gmail.com` when present.

## Production deployment (Azure VM)

1. Create `.env` in the repo root on the VM (git-ignored):

```env
POSTGRES_PASSWORD=<strong-password>
JWT_KEY=<random-64-char-secret>
SERVICE_API_KEY=<random-64-char-secret>
GOOGLE_CLIENT_ID=<google-oauth-web-client-id>
```

2. Start the production stack. Stop the dev stack first, because both files use the same container names:

```bash
docker compose down
docker compose -f docker-compose.prod.yml --env-file .env up -d --build
```

3. Network rules:
   - Postgres publishes no port.
   - The API binds to `127.0.0.1:8080` only. If the Next.js BFF runs on another host, add a TLS reverse proxy and allow only that host.
   - Azure NSG: deny inbound `5432`, `5435`, and `8080` from the internet.

4. Swagger is disabled in Production. `Google:BypassValidation` is forced off.

## Tests

```bash
dotnet test
```

## Notes

- Schema applied automatically on API startup from `001_schema.sql` (and also on first Postgres volume init)
- Communities are seeded on startup; users can set `communityId` via `PUT /api/users/me`
- Listing quantity is reserved on **approve** and released on cancel (post-approve); return restores quantity
- Payment gateway integration is intentionally out of scope; payments are tracked as `PENDING` / `REFUND_PENDING`
