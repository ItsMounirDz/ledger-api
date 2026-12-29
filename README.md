# ledger-api

`ledger-api` is a small REST API built with C# and ASP.NET Core Minimal APIs on .NET 10 (`net10.0`), backed by SQLite. It is the backend companion to the existing WinForms desktop app `expenses-tracker` and exposes user-scoped monthly personal-expense reporting over HTTP: login, categories, expenses, monthly summaries, and settings. Data access uses ADO.NET with parameterized SQL and no ORM.

## Authentication

`POST /login` exchanges a username and password for a JWT. Every other endpoint requires the token in an `Authorization: Bearer <token>` header.

- Passwords are stored as BCrypt hashes and verified with `BCrypt.Net`.
- Tokens are signed with HMAC-SHA256 using `JWT_SECRET` and validated against `JWT_ISSUER`, `JWT_AUDIENCE`, and their configured lifetime.
- Expense queries and deletes are scoped to the authenticated user's id from the token.

## Endpoints

All paths are relative to the base URL printed by `dotnet run` (`http://localhost:5267` with the included `http` launch profile). Every endpoint except `POST /login` returns `401 Unauthorized` when the bearer token is missing, invalid, or expired.

| Method | Path | Auth | Params / Body | Success | Errors |
|---|---|---|---|---|---|
| `POST` | `/login` | Anonymous | JSON body: `{ username, password }` | `200 OK` — `{ token }` | `400 Bad Request` — missing username or password; `401 Unauthorized` — invalid credentials |
| `GET` | `/categories` | Bearer | — | `200 OK` — all categories | — |
| `GET` | `/expenses?year=&month=` | Bearer | Query: `year`, `month` | `200 OK` — expenses for the month | `400 Bad Request` — missing params, `year` outside 1–9998, or `month` outside 1–12 |
| `POST` | `/expenses` | Bearer | JSON body: `{ amount, category_id, date, note }` | `201 Created` — `{ id }` with `Location: /expenses/{id}` | `400 Bad Request` — `amount <= 0`, invalid `category_id`, missing/invalid `date`, or category does not exist; `500 Internal Server Error` — unexpected insert failure |
| `DELETE` | `/expenses/{expenseId}` | Bearer | Path: `expenseId` | `204 No Content` | `400 Bad Request` — invalid id; `404 Not Found` — id does not exist or belongs to another user |
| `GET` | `/summary?year=&month=` | Bearer | Query: `year`, `month` | `200 OK` — `{ totals, monthlyTotal }` | `400 Bad Request` — missing params, `year` outside 1–9998, or `month` outside 1–12 |
| `GET` | `/settings/{key}` | Bearer | Path: `key` | `200 OK` — stored string value, or `""` when unset | — |

## Example Requests and Responses

The values below are illustrative.

### Log in

```http
POST /login
Content-Type: application/json
```

```json
{
  "username": "admin",
  "password": "admin123"
}
```

`200 OK`:

```json
{
  "token": "<jwt>"
}
```

Use the returned token as `Authorization: Bearer <jwt>` on the requests below.

### List categories

```http
GET /categories
Authorization: Bearer <jwt>
```

`200 OK`:

```json
[
  { "id": 1, "name": "Food" },
  { "id": 2, "name": "Transportation" }
]
```

### Create an expense

```http
POST /expenses
Authorization: Bearer <jwt>
Content-Type: application/json
```

```json
{
  "amount": 45.35,
  "category_id": 1,
  "date": "2026-12-24",
  "note": "Lunch"
}
```

`201 Created`:

```json
{
  "id": 1
}
```

### List expenses for a month

```http
GET /expenses?year=2026&month=12
Authorization: Bearer <jwt>
```

`200 OK`:

```json
[
  {
    "id": 1,
    "amount": 45.35,
    "category_id": 1,
    "date": "2026-12-24T00:00:00",
    "note": "Lunch"
  }
]
```

### Get a monthly summary

```http
GET /summary?year=2026&month=12
Authorization: Bearer <jwt>
```

`200 OK`:

```json
{
  "totals": {
    "Food": 45.35
  },
  "monthlyTotal": 45.35
}
```

### Delete an expense

```http
DELETE /expenses/1
Authorization: Bearer <jwt>
```

`204 No Content` (no response body).

### Read a setting

```http
GET /settings/currency
Authorization: Bearer <jwt>
```

`200 OK` — the stored value as a JSON string, or `""` if the key has not been set.

## How to Run

Requires the .NET 10 SDK. From the project root:

1. Create the local environment file:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Fill in `.env`:

   ```dotenv
   JWT_SECRET=<long random secret>
   JWT_ISSUER=LedgerApi
   JWT_AUDIENCE=LedgerFrontEnd
   JWT_EXP=30
   ```

   `JWT_EXP` is the token lifetime in minutes (defaults to `60` if omitted). `JWT_SECRET` must be a long, random value; do not use the placeholder.

3. Start the API:

   ```powershell
   dotnet run
   ```

- `DotNetEnv` loads `.env` from the working directory, so run from the project root.
- The included `http` launch profile sets the URL to `http://localhost:5267` and `ASPNETCORE_ENVIRONMENT=Development`.
- In Development, Swagger UI is at `http://localhost:5267/swagger` and the OpenAPI document is at `http://localhost:5267/openapi/v1.json`.
- The SQLite database is created automatically on first run under the build output directory: `bin/Debug/net10.0/Data/expenses.db` for a default `dotnet run`. The repository's `Data/expenses.db` is not used by that configuration.
- Startup applies the idempotent schema, seeds nine default categories if `categories` is empty, and seeds a default user if `users` is empty.
- The default seeded login is `admin` / `admin123`.

## How to Test

![Swagger UI showing the LedgerApi endpoints, bearer authorization, and schemas](docs/swagger-ui.png)

- Swagger UI is available in Development. Call `POST /login` first, then click **Authorize** and paste the returned JWT token to call protected endpoints.
- The included `LedgerApi.http` file contains manual request examples with expected statuses. Its checked-in bearer tokens expire and several requests omit authorization headers, so log in and update the headers before using it.
- There is no automated test suite yet; testing is manual.

## Architecture

Flow: **HTTP → JWT bearer authentication → Endpoint (`Program.cs`) → Service → DBHelper → SQLite**

```
HTTP request
    │
    ▼
Authentication / authorization
    │  JWT bearer (all endpoints except POST /login)
    ▼
Endpoint (Program.cs)
    │  request-shape + business validation → 400
    ▼
Service layer
    AuthService, ExpenseService, CategoryService, SettingsService, CurrencyService
    │  data operations (scoped by user id where applicable)
    ▼
DBHelper
    │  connection setup + PRAGMA foreign_keys = ON
    ▼
SQLite
    └─ integrity constraints: CHECK amount > 0, FOREIGN KEY user_id/category_id, UNIQUE keys
```

- Authentication layer: validates JWT signature, issuer, audience, and lifetime; `POST /login` verifies the BCrypt password hash and issues a token.
- Endpoint layer: validates request shape and business rules, returning `400 Bad Request` on missing or invalid input.
- Service layer: focused on data operations; business checks would move into services if a second consumer were added. `CurrencyService` exists but is not currently called by an endpoint.
- `DBHelper`: opens SQLite connections, enables `PRAGMA foreign_keys = ON` on every connection, and seeds initial data.
- Database constraints: `CHECK amount > 0`, foreign keys, and unique constraints remain the final integrity guarantee.

## Project Structure

```
ledger-api/
├─ Program.cs (endpoint mapping, JWT setup, OpenAPI/Swagger, startup DB init)
├─ LedgerApi.csproj (net10.0, package references, schema copy rules)
├─ Data/ (DBHelper.cs, schema.sql, tracked expenses.db)
├─ Models/ (Category.cs, Expense.cs, LoginRequest.cs, User.cs)
├─ Services/ (AuthService.cs, CategoryService.cs, CurrencyService.cs, ExpenseService.cs, SettingsService.cs)
├─ docs/ (swagger-ui.png — Swagger UI screenshot)
├─ .env.example (JWT environment variable template)
├─ LedgerApi.http (manual request examples)
└─ README.md
```

## Database

| Table | Role |
|---|---|
| `users` | Stores accounts: `id`, unique `username`, and BCrypt `password` hash. |
| `categories` | Stores expense categories. |
| `expenses` | Stores user-scoped expenses: `user_id`, amount, category id, date, and note. |
| `settings` | Stores key/value settings returned by `GET /settings/{key}`. |

- **Schema:** Defined in `Data/schema.sql`; the schema script is idempotent (`CREATE TABLE IF NOT EXISTS`).
- **Active file:** `<AppContext.BaseDirectory>/Data/expenses.db`, which is `bin/Debug/net10.0/Data/expenses.db` under the default `dotnet run`. `schema.sql` is copied to the output directory by `LedgerApi.csproj`.
- **Self-initialization:** Startup applies the schema, seeds the nine default categories if the table is empty, and seeds `admin` / `admin123` if `users` is empty.
- **No migrations:** There is no migration framework. Existing databases created before authentication was added do not receive the new `expenses.user_id` column from `CREATE TABLE IF NOT EXISTS`.
- **Dates:** Stored as `yyyy-MM-dd` text by convention.
- **Money:** Stored as SQLite `REAL` and modeled as C# `double`.
- **Foreign keys:** `PRAGMA foreign_keys = ON` is enabled on every connection.
- **Data access:** ADO.NET with parameterized SQL; no ORM.
- **Tracked DB file:** `Data/expenses.db` is still tracked in Git even though `.gitignore` now ignores new `Data/*.db` files. It is not the file used by the default `dotnet run` path.

## Technical Highlights

- **JWT authentication:** HS256-signed tokens with issuer, audience, lifetime, and signing-key validation; `POST /login` is anonymous.
- **Password hashing:** Passwords are hashed and verified with BCrypt.
- **Swagger/OpenAPI:** The OpenAPI document defines a bearer security scheme, and Swagger UI marks protected endpoints with a lock icon (except `/login`).
- **Parameterized SQL:** Queries use ADO.NET parameters; no ORM is used.
- **User isolation:** Expense list, summary, and delete operations filter by the authenticated user's id from the token.
- **Foreign-key enforcement:** `PRAGMA foreign_keys = ON` is applied to every SQLite connection.
- **Explicit status codes:** Endpoints return `200`, `201`, `204`, `400`, `401`, `404`, and `500` responses for success, validation, authentication, missing-resource, and unexpected failure paths.
- **Validation and integrity:** Endpoints validate request shape and business rules and return `400`; database constraints (`CHECK amount > 0`, foreign keys, unique keys) remain the final integrity guarantee. Business checks would move into services if a second consumer were added.
- **Self-initializing database:** Startup runs the idempotent schema and seeds default categories and a default user when empty.
- **Separated responsibilities:** Endpoint mapping and validation stay in `Program.cs`; services and `DBHelper` handle authentication and data access.

## Limitations / Known Issues

- The app seeds `admin` / `admin123` whenever `users` is empty. There is no registration, password-change, or user-management endpoint, and no login rate limiting. Replace the default account before real use.
- Existing pre-auth databases are not migrated: `CREATE TABLE IF NOT EXISTS` will not add `expenses.user_id`, so those databases fail when querying expenses.
- The active database lives under the build output (`AppContext.BaseDirectory`), so `dotnet clean`, switching Debug/Release, or publishing uses a separate or removable database.
- Money is stored as SQLite `REAL` / C# `double`, so floating-point precision is not guaranteed for currency values.
- `year=9999` is rejected for both `/expenses` and `/summary` to avoid the next-month date overflow; valid years are 1–9998.
- Startup validates `JWT_SECRET` only; missing `JWT_ISSUER` or `JWT_AUDIENCE` is detected when a token is generated.
- `LedgerApi.http` contains expired hard-coded tokens and requests with missing `Authorization` headers.
- `GET /settings/{key}` is the only settings endpoint; there is no API for setting values, and `CurrencyService` is not wired to an endpoint.
- No update (`PUT`/`PATCH`) endpoint; expenses can only be created, listed, or deleted.
- No pagination, no automated tests, SQLite only, and no deployment setup (no Docker or hosting configuration).

## License

Released under the [MIT License](LICENSE).
