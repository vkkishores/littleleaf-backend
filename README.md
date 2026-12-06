# LittleLeaf Backend

ASP.NET Core Web API for the LittleLeaf community book rental platform.

## Stack

- .NET 8 / ASP.NET Core Web API
- PostgreSQL 16 (Docker, host port `5435`)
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

## Quick start

### 1. Start PostgreSQL

```bash
docker compose up -d
```

### 2. Configure

Edit `src/LittleLeaf.API/appsettings.json` (or use env vars):

- `ConnectionStrings:Default`
- `Jwt:Key`
- `Google:ClientId` (your Google OAuth web client ID)
- Set `Google:BypassValidation` to `false` outside local dev

### 3. Run API

```bash
dotnet run --project src/LittleLeaf.API
```

Swagger UI: `https://localhost:7xxx/swagger` (port shown in console).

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

## Main endpoints

- Auth: `POST /api/auth/google`
- Users: `GET/PUT /api/users/me`, addresses under `/api/users/me/addresses`
- Books / Listings / Discovery / Rentals / Payments / Notifications / Dashboards as in the BRD

## Tests

```bash
dotnet test
```

## Notes

- Schema applied automatically on startup from `001_schema.sql`
- Listing quantity is reserved on **approve** and released on cancel (post-approve), reject is pre-reserve, and return restores quantity
- Payment gateway integration is intentionally out of scope; payments are tracked as `PENDING` / `REFUND_PENDING`
