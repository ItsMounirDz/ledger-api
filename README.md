# ledger-api

A small REST API for tracking personal expenses, built with ASP.NET Core Minimal APIs and SQLite. It's the backend companion to my `expenses-tracker` desktop app and lets you log in, manage expenses, view monthly totals, and read settings.

The project is intentionally lightweight: no ORM, no unnecessary layers, just clean endpoints, services, and ADO.NET queries against SQLite.

## What it does

- **JWT login** with BCrypt-hashed passwords
- **User-scoped expenses** — each user only sees and deletes their own records
- **Monthly summaries** with totals by category
- **Accurate money handling** — amounts are accepted with up to 2 decimal places and stored as integer cents, with `decimal` math for totals
- **SQLite storage** using parameterized ADO.NET queries and foreign keys
- **Swagger UI** with bearer auth support, so every endpoint can be tested in the browser

## Tech stack

- C# / .NET 10
- ASP.NET Core Minimal APIs
- SQLite (`System.Data.SQLite`)
- JWT bearer authentication
- BCrypt.Net for password hashing
- DotNetEnv for local configuration
- OpenAPI + Swagger UI

## Getting started

You'll need the .NET 10 SDK.

1. Create your local environment file:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Fill in the values in `.env`:

   ```dotenv
   JWT_SECRET=your-long-random-secret
   JWT_ISSUER=LedgerApi
   JWT_AUDIENCE=LedgerFrontEnd
   JWT_EXP=30
   ```

   `JWT_EXP` is the token lifetime in minutes. It defaults to `60` if omitted.

3. Run the API from the project root:

   ```powershell
   dotnet run
   ```

The API starts at `http://localhost:5267`. Swagger UI is available at `http://localhost:5267/swagger`.

On first run, the app creates `bin/Debug/net10.0/Data/expenses.db`, sets up the schema, and seeds the default categories. In **Development**, it also creates a local demo account so you can log in right away:

```text
username: admin
password: admin123
```

The demo account only exists in Development — outside Development, no account is seeded automatically.

## API overview

All endpoints except `POST /login` require an `Authorization: Bearer <token>` header.

| Method | Endpoint | What it does |
|---|---|---|
| `POST` | `/login` | Log in and get a JWT |
| `GET` | `/categories` | List expense categories |
| `GET` | `/expenses?year=&month=` | List your expenses for a month |
| `POST` | `/expenses` | Add an expense |
| `DELETE` | `/expenses/{expenseId}` | Delete one of your expenses |
| `GET` | `/summary?year=&month=` | Get category totals and the monthly total |
| `GET` | `/settings/{key}` | Read a setting value |

Validation errors return `400`, missing or invalid tokens return `401`, and unknown expenses return `404`. Expense amounts must be greater than zero and have at most two decimal places.

### Example: add an expense

```http
POST /expenses
Authorization: Bearer <token>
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

Response:

```json
{
  "id": 1
}
```

## Trying it out

![Swagger UI showing the LedgerApi endpoints, bearer authorization, and request schemas](docs/swagger-ui.png)

Swagger is the easiest way to explore the API:

1. Call `POST /login` with the development demo account.
2. Copy the returned token.
3. Click **Authorize** in Swagger and paste the token.
4. Try any of the protected endpoints.

The included `LedgerApi.http` file starts with a login request and reuses the returned token automatically as `{{token}}`, so you can step through the main flows without copying tokens by hand.

There are no automated tests yet — testing is manual through Swagger and `LedgerApi.http`.

## How it's put together

```text
HTTP request
    │
    ▼
JWT authentication
    │
    ▼
Endpoints (Program.cs)
    │  validate the request
    ▼
Services
    │  AuthService, ExpenseService, CategoryService, SettingsService
    ▼
DBHelper
    │
    ▼
SQLite
```

- `Program.cs` maps the endpoints and handles request validation, JWT setup, and OpenAPI configuration.
- Services keep authentication and data logic separate from the endpoint definitions.
- `DBHelper` opens connections, enables foreign keys, and seeds the database on startup.
- The database schema lives in `Data/schema.sql`. Expenses are linked to users and categories through foreign keys, amounts are stored as integer cents, and amounts must be positive.

### Project layout

```text
ledger-api/
├─ Program.cs
├─ LedgerApi.csproj
├─ Data/            DBHelper.cs, schema.sql
├─ Models/          Expense, Category, User, LoginRequest
├─ Services/        Auth, Expense, Category, Settings, Currency
├─ docs/            swagger-ui.png
├─ .env.example
├─ LedgerApi.http
└─ README.md
```

## What I'd add next

These are the things I'd tackle if I kept building this out:

- Automated tests for the endpoints and services
- Database migrations so older local databases upgrade cleanly
- An update-expense endpoint and pagination for larger lists
- A real account setup flow, plus rate limiting on login
- Deployment setup (Docker or a small hosted environment)

## License

Released under the [MIT License](LICENSE).
