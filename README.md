# ledger-api

`ledger-api` is a small REST API built with C# and ASP.NET Core Minimal APIs on .NET 11, backed by SQLite. It is the backend companion to the existing WinForms desktop app `expenses-tracker` and exposes monthly personal-expense reporting over HTTP: categories, expenses, monthly summaries, and settings. Data access uses ADO.NET with parameterized SQL and no ORM.

## Endpoints

All paths are relative to the base URL printed by `dotnet run`.

| Method | Path | Params / Body | Success | Errors |
|---|---|---|---|---|
| `GET` | `/categories` | — | `200 OK` — all categories | — |
| `GET` | `/expenses?year=&month=` | Query: `year`, `month` | `200 OK` — expenses for the month | `400 Bad Request` — `year` or `month` missing, or `month` outside 1–12 |
| `POST` | `/expenses` | JSON body: `{ amount, category_id, date, note }` | `201 Created` — with the new `id` | `400 Bad Request` — `amount <= 0`, invalid `category_id`, or category does not exist; `500 Internal Server Error` — unexpected DB insert failure |
| `DELETE` | `/expenses/{expenseId}` | Path: `expenseId` | `204 No Content` | `400 Bad Request` — invalid id; `404 Not Found` — id does not exist |
| `GET` | `/summary?year=&month=` | Query: `year`, `month` | `200 OK` — monthly total and totals by category | `400 Bad Request` — `year` or `month` missing or invalid |
| `GET` | `/settings/{key}` | Path: `key` | `200 OK` — setting value | — |

## Example Requests and Responses

The values below are illustrative.

### List categories

```
GET /categories
```

`200 OK`:

```json
[
  { "id": 1, "name": "Food" },
  { "id": 2, "name": "Transportation" }
]
```

### Create an expense

```
POST /expenses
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

```
GET /expenses?year=2026&month=12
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

```
GET /summary?year=2026&month=12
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

```
DELETE /expenses/1
```

`204 No Content` (no response body).

## How to Run

From the project root:

```
dotnet run
```

- The SQLite database file is created automatically on first run.
- On startup, the app applies the idempotent schema and seeds default categories if the categories table is empty.
- `dotnet run` prints the base URL, for example `http://localhost:5xxx`.

## How to Test

- Use the included `LedgerApi.http` file with the VS Code REST Client extension.
- Swagger UI is also available for exploring and testing the endpoints.
- There is no automated test suite yet; testing is manual.

## Architecture

Flow: **Endpoint (`Program.cs`) → Service → DBHelper → SQLite**

```
Endpoint (Program.cs)
    │  request-shape validation → 400
    ▼
Service layer
    ExpenseService, CategoryService, SettingsService
    │  business rules
    ▼
DBHelper
    │  connection setup + PRAGMA foreign_keys = ON
    ▼
SQLite
```

- Endpoint layer: validates request shape and returns `400 Bad Request` on missing or invalid input.
- Service layer: owns business rules and calls `DBHelper` for data access.
- `DBHelper`: opens SQLite connections and enables `PRAGMA foreign_keys = ON` on every connection.
- Database constraints: the final safety net.

## Project Structure

```
ledger-api/
├─ Program.cs (endpoint mapping + startup DB init)
├─ Data/ (DBHelper.cs, schema.sql)
├─ Models/ (Expense.cs, Category.cs)
├─ Services/ (ExpenseService.cs, CategoryService.cs, SettingsService.cs)
├─ LedgerApi.http (example requests)
└─ README.md
```

## Database

| Table | Role |
|---|---|
| `categories` | Stores expense categories. |
| `expenses` | Stores individual expenses: amount, category id, date, and note. |
| `settings` | Stores key/value settings returned by `GET /settings/{key}`. |

- **Schema:** Defined in `Data/schema.sql`; the schema script is idempotent.
- **Self-initialization:** The schema is applied on startup, and default categories are seeded if the table is empty.
- **Dates:** Stored as `yyyy-MM-dd` text by convention.
- **Foreign keys:** `PRAGMA foreign_keys = ON` is enabled on every connection.
- **Data access:** ADO.NET with parameterized SQL; no ORM.
- **Database file:** Created automatically on first run.

## Technical Highlights

- **Parameterized SQL:** Queries use ADO.NET parameters; no ORM is used.
- **Foreign-key enforcement:** `PRAGMA foreign_keys = ON` is applied to every SQLite connection.
- **Explicit status codes:** Endpoints return the listed `200`, `201`, `204`, `400`, `404`, and `500` responses for success, validation, missing-resource, and unexpected insert-failure paths.
- **Layered validation:** Endpoints validate request shape and return `400`; services own business rules; database constraints are the final safety net.
- **Self-initializing database:** Startup runs the idempotent schema and seeds default categories when empty.
- **Separated responsibilities:** Endpoint mapping stays in `Program.cs`; services and `DBHelper` handle business logic and data access.

## Limitations / Next Steps

- No authentication or authorization.
- No update (`PUT`/`PATCH`) endpoint; expenses can only be created, listed, or deleted.
- No pagination.
- SQLite only; the database path is fixed.
- Dates are stored as `yyyy-MM-dd` text by convention.
- Not deployed: no Docker and no hosting setup.
- No automated test suite yet; testing is manual via `LedgerApi.http` only.

## License

Released under the [MIT License](LICENSE).
