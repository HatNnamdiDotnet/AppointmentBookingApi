# Appointment Booking API

A REST API built with **ASP.NET Core (.NET 10)**, **Swagger/OpenAPI**, **JWT authentication** and **EF Core (SQLite)**.
It lets staff book, reschedule and cancel appointments, and stops two bookings from overlapping on the same service.

## Features
- JWT bearer auth with role-based access (`Admin`, `Staff`)
- Paged list endpoint with a status filter
- Double-booking protection (409 Conflict)
- Consistent error responses (RFC 7807 ProblemDetails) from one global exception handler
- Swagger UI with an Authorize button and documented 401/403/404/409/422 responses
- Layered structure: controllers, services, data, DTOs (entities are never exposed)
- Unit tests with xUnit (overlap, past dates, idempotent cancel, paging)

## Run it
```bash
dotnet run --project src/AppointmentBooking.Api
```
Open `https://localhost:<port>/swagger`, call `POST /api/auth/login`, then click **Authorize** and paste the token.

Demo accounts (Development only, in `appsettings.Development.json`):

| User  | Password     | Role  |
|-------|--------------|-------|
| admin | Admin#12345  | Admin |
| staff | Staff#12345  | Staff |

## Endpoints
| Method | Route | Access |
|--------|-------|--------|
| POST | `/api/auth/login` | Public |
| GET | `/api/appointments?status=&page=&pageSize=` | Any signed-in user |
| GET | `/api/appointments/{id}` | Any signed-in user |
| POST | `/api/appointments` | Any signed-in user |
| PUT | `/api/appointments/{id}/reschedule` | Any signed-in user |
| POST | `/api/appointments/{id}/cancel` | Any signed-in user |
| DELETE | `/api/appointments/{id}` | Admin only |
| GET | `/health` | Public |

Example booking body:
```json
{
  "customerName": "Ada Obi",
  "customerEmail": "ada@example.com",
  "serviceType": "Consultation",
  "startsAtUtc": "2026-12-20T10:00:00Z",
  "durationMinutes": 30
}
```

## Test
```bash
dotnet test
```

## Design decisions
- **Thin controllers, logic in a service layer.** The rules can be tested without HTTP.
- **DTOs as the contract.** The database model can change without breaking clients.
- **UTC only.** Times must end with `Z`, which avoids time zone bugs.
- **Injected `TimeProvider`.** Tests control the clock instead of depending on real time.
- **Secrets stay out of the repo.** `Jwt:Key` is empty in `appsettings.json`; use user-secrets or `Jwt__Key` in production.

## Known limits and next steps
- Two requests at the same instant could still both pass the overlap check. A production fix is a serializable transaction or a database constraint.
- Replace the demo users with a real identity provider (Azure AD) and refresh tokens.
- Switch `EnsureCreated` to EF Core migrations, and add Docker and a CI pipeline.
