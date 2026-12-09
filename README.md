# Meeting Room Booking API

[![CI](https://github.com/StanislavFedorniak/meeting-room-booking-api/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/StanislavFedorniak/meeting-room-booking-api/actions/workflows/ci.yml)

A small ASP.NET Core Web API for booking meeting rooms. It lists rooms, shows a room's schedule for a UTC date, creates bookings without overlaps and cancels bookings while keeping their history.

## Quick start

```bash
# in the repository root
docker compose up -d --build   # PostgreSQL + API; migrations and seed run on startup
dotnet test                    # integration tests (Docker must be running)

# in client/
npm ci
npm start                      # optional UI
```

Swagger UI: http://localhost:5080/swagger, client: http://localhost:4200

## Tech stack

- .NET 10, ASP.NET Core Web API with controllers
- PostgreSQL 18, EF Core 10 with Npgsql; migrations and seed data in code
- OpenAPI document from `Microsoft.AspNetCore.OpenApi`, browsed with Swagger UI
- xUnit v3, `WebApplicationFactory`, Testcontainers for PostgreSQL
- Docker Compose, GitHub Actions (build, format check, tests)
- Optional client: Angular 22, Bootstrap 5.3

## Architecture

Layers; dependencies point inward, so the booking rules do not know about EF Core, HTTP or external libraries.

| Project | Responsibility | References |
|---|---|---|
| `MeetingRoomBooking.Core` | Entities (`Room`, `Booking`, `User`), enums, domain exceptions, repository interfaces, ports for external services (`IPasswordHasher`) | nothing |
| `MeetingRoomBooking.Services` | Booking, authentication and user rules (`IRoomService`, `IBookingService`, `IAuthService`, `IUserService`) | Core |
| `MeetingRoomBooking.Data` | `BookingDbContext`, entity configurations, migrations, seed data, repository implementations | Core, EF Core |
| `MeetingRoomBooking.Integrations` | Adapters for the Core ports: password hashing with ASP.NET Core Identity's `PasswordHasher<T>` | Core |
| `MeetingRoomBooking.Api` | Controllers, request/response DTOs, mapping, ProblemDetails, JWT issuing and authentication setup, DI composition, OpenAPI | Services; Data and Integrations only for DI registration |

Controllers validate request DTOs and map them to service inputs; services apply the booking rules through repository interfaces; repositories in Data talk to PostgreSQL. Domain exceptions become ProblemDetails responses in one `IExceptionHandler`.

## Getting started

Prerequisites: [Docker](https://docs.docker.com/get-docker/) with Compose; [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) for the tests and for running the API without Docker; [Node.js 24](https://nodejs.org/) for the client.

### Run the API

Everything in Docker:

```bash
docker compose up -d --build
```

Or the database in Docker and the API locally:

```bash
docker compose up -d db
dotnet run --project src/MeetingRoomBooking.Api
```

The API runs on `http://localhost:5080`, with Swagger UI at `/swagger`. Stop with `docker compose down` (add `-v` to delete the database).

### Database

No manual setup. In `Development` (both options above) the API applies EF Core migrations on startup. They create the schema, the `btree_gist` extension, the overlap constraint (see [Booking rules](#booking-rules)) and seed three rooms:

| Id | Name | Capacity |
|---|---|---|
| 1 | Orion | 4 |
| 2 | Vega | 8 |
| 3 | Andromeda | 16 |

The connection string is `ConnectionStrings:Default` in `src/MeetingRoomBooking.Api/appsettings.Development.json`.

In `Development` the API also adds test users if they are missing (see [Authentication](#authentication)). They are created at startup, not by a migration, so accounts with known passwords never reach a non-development database.

### Client (optional)

One Angular screen: choose a room and a UTC date, view the schedule, create a booking and see API errors. Start the API first, then:

```bash
cd client
npm ci
npm start
```

Open http://localhost:4200. Booking start and end are entered in UTC, the same as the schedule date.

The client does not log in yet, so with authentication enabled the API answers it with 401. Login in the client is a separate follow-up.

## Authentication

Every endpoint except login and register requires a JWT access token: `Authorization: Bearer <token>`. Without a valid token the API returns 401 ProblemDetails. The API issues the tokens itself; there is no external identity provider.

1. `POST /api/auth/login` with email and password returns `accessToken` and `expiresAtUtc`.
2. Send the token in the `Authorization` header. In Swagger UI, click **Authorize** and paste the token.

Test users (seeded in `Development` only, dev-only credentials):

| Email | Password | Role |
|---|---|---|
| `alice@example.com` | `Password123!` | User |
| `bob@example.com` | `Password123!` | User |
| `admin@example.com` | `Password123!` | Admin |

New users can register with `POST /api/auth/register`; they always get the `User` role.

- Passwords are hashed with ASP.NET Core Identity's `PasswordHasher<T>` (PBKDF2). Emails are case-insensitive (stored in lower case) and unique.
- A wrong password and an unknown email return the same 401, and take the same time, so the response does not reveal whether an account exists.
- Tokens are signed with HMAC-SHA256 and carry `sub` (user id), `email` and `role`.

Settings come from the `Jwt` section and are validated on startup:

| Setting | Default | Meaning |
|---|---|---|
| `Jwt:SigningKey` | dev key in `appsettings.Development.json` only | HMAC key, at least 32 characters |
| `Jwt:Issuer` | `MeetingRoomBooking` | `iss` claim, validated |
| `Jwt:Audience` | `MeetingRoomBooking` | `aud` claim, validated |
| `Jwt:AccessTokenLifetime` | `01:00:00` | Token lifetime |

Docker Compose passes the key as `Jwt__SigningKey` and uses the `JWT_SIGNING_KEY` environment variable when it is set. Outside `Development` the key must come from the environment; the app does not start without it.

Known limitations: no refresh tokens (log in again after expiry), no logout or token revocation, no password reset, no external identity providers.

## API reference

All times are in UTC. Request times must be ISO 8601 with an explicit offset or `Z`. Every endpoint except login and register also returns 401 without a valid token.

| Method | Route | Description | Success | Errors |
|---|---|---|---|---|
| `POST` | `/api/auth/login` | Log in and get an access token (anonymous) | 200 | 400, 401 |
| `POST` | `/api/auth/register` | Register a user with the `User` role (anonymous) | 201 + `Location` | 400, 409 |
| `GET` | `/api/users/me` | The current user | 200 | — |
| `GET` | `/api/rooms` | List rooms with their price, ordered by name | 200 | — |
| `GET` | `/api/rooms/{roomId}/bookings?date=YYYY-MM-DD` | Confirmed and pending-payment bookings of a room that overlap the UTC day, ordered by start | 200 | 400, 404 |
| `GET` | `/api/bookings/mine` | The current user's bookings in any status, upcoming first | 200 | — |
| `GET` | `/api/bookings/{id}` | Get your own booking (any booking for an admin), including a cancelled one | 200 | 404 |
| `POST` | `/api/bookings` | Create a booking owned by the current user | 201 + `Location` | 400, 404, 409 |
| `POST` | `/api/bookings/{id}/cancel` | Cancel your own booking (any booking for an admin) | 200 | 403, 404, 409 |

### Log in

```http
POST /api/auth/login
Content-Type: application/json

{ "email": "alice@example.com", "password": "Password123!" }
```

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "tokenType": "Bearer",
  "expiresAtUtc": "2026-12-09T11:48:05Z",
  "user": { "id": 1, "email": "alice@example.com", "displayName": "Alice", "role": "User" }
}
```

### Register

```http
POST /api/auth/register
Content-Type: application/json

{ "email": "carol@example.com", "password": "Secret-123", "displayName": "Carol" }
```

`email` must be a valid address (at most 256 characters), `password` 8 to 128 characters, `displayName` not blank and at most 100 characters. Response `201 Created` with `Location: /api/users/me` and the user in the same shape as `user` above. An email that is already registered, in any letter case, returns 409. Registering does not log in: call login next.

### List rooms

```http
GET /api/rooms
```

```json
[
  { "id": 3, "name": "Andromeda", "capacity": 16, "pricePerHourEur": null, "isPaid": false },
  { "id": 1, "name": "Orion", "capacity": 4, "pricePerHourEur": null, "isPaid": false },
  { "id": 4, "name": "Sirius", "capacity": 10, "pricePerHourEur": 25.00, "isPaid": true },
  { "id": 2, "name": "Vega", "capacity": 8, "pricePerHourEur": null, "isPaid": false }
]
```

`pricePerHourEur` is `null` for a free room. Orion, Vega and Andromeda are free; Sirius is the seeded paid room.

### Create a booking

```http
POST /api/bookings
Content-Type: application/json

{
  "roomId": 1,
  "title": "Sprint planning",
  "start": "2026-12-10T09:00:00Z",
  "end": "2026-12-10T10:00:00Z"
}
```

All fields are required; `title` is trimmed, not blank, at most 200 characters. The owner is always the user from the token; an `ownerId` in the body is ignored. Response `201 Created` with `Location: /api/bookings/1`:

```json
{
  "id": 1,
  "roomId": 1,
  "title": "Sprint planning",
  "startUtc": "2026-12-10T09:00:00Z",
  "endUtc": "2026-12-10T10:00:00Z",
  "status": "Confirmed",
  "createdAtUtc": "2026-12-08T13:47:09.680157Z",
  "cancelledAtUtc": null,
  "paymentDueAtUtc": null,
  "isMine": true
}
```

A booking of a free room is `Confirmed` at once. A booking of a paid room is created as `PendingPayment` with `paymentDueAtUtc` (creation time + `Payments:PendingTimeout`); `paymentDueAtUtc` is set only while the booking is pending. See [Booking lifecycle](#booking-lifecycle).

`isMine` tells whether the current user owns the booking. Booking responses never carry the owner's id, name or email.

### Room schedule for a UTC date

```http
GET /api/rooms/1/bookings?date=2026-12-11
```

Returns the bookings that hold the slot (`Confirmed` and `PendingPayment`, with their `status`) in the same shape, including those that only partly overlap the day: a booking from `2026-12-10T23:00Z` to `2026-12-11T01:00Z` is returned for both dates. Every authenticated user sees all bookings of the room; other users' bookings have `isMine: false`.

### My bookings

```http
GET /api/bookings/mine
```

Returns the current user's bookings in every status: those that have not ended yet first, earliest start first, then past ones, latest start first. There is no paging.

### Cancel a booking

```http
POST /api/bookings/1/cancel
```

Returns `200 OK` with the booking in `Cancelled` status and `cancelledAtUtc` set. It is a `POST` rather than `DELETE` because the record is kept. Both `Confirmed` and `PendingPayment` bookings can be cancelled; cancelling a pending one stops waiting for its payment.

### Ownership

Every booking has an owner: the user who created it. Ownership is checked in the service layer, not only in the client.

- **Rooms and schedules** are visible to every authenticated user.
- **Owner or admin.** Only the owner, or a user with the `Admin` role, can view a booking by id or cancel it.
- **Another user's booking:** `GET /api/bookings/{id}` returns 404, so details of other users' bookings are not revealed. `POST /api/bookings/{id}/cancel` returns 403: the booking id is visible in the room schedule anyway, and a clear "not allowed" is more useful to the client than a misleading "not found".
- **Bookings made before ownership existed** are assigned by the migration to a system user `legacy-owner@system.local`, created only when such bookings exist. It has no password, so nobody can log in as it; an admin can cancel these bookings.

## Booking rules

- **End after start**, otherwise 400.
- **Time limits**, otherwise 400: `start` is not in the past (error key `start`), at most 90 days ahead (`start`); the duration is from 15 minutes to 8 hours (`end`).
- **No overlaps** between slot-holding bookings (`Confirmed` and `PendingPayment`) of one room, otherwise 409. Bookings are half-open intervals `[start, end)`, so **back-to-back is allowed** (10:00–11:00 after 09:00–10:00).
- **Cancelled, failed and expired bookings free their slot**: they take no part in the overlap check. Cancel is soft: the row stays with `status = Cancelled`. Cancelling twice returns 409. A booking that has already started cannot be cancelled (409), so history is not rewritten.
- **Safe under concurrent requests.** Besides the service check, PostgreSQL enforces the rule with an exclusion constraint; a violation (SQLSTATE `23P01`) also returns 409:

  ```sql
  EXCLUDE USING gist ("RoomId" WITH =, tstzrange("StartUtc", "EndUtc", '[)') WITH &&)
  WHERE ("Status" IN ('PendingPayment', 'Confirmed'))
  ```

  Status changes (cancel, expiry) use optimistic concurrency with PostgreSQL's `xmin` as the row version: when two requests change the same booking at once, the first one wins and the other gets 409 instead of silently overwriting it.

- **UTC days.** The schedule for `date` covers `[date 00:00Z, date+1 00:00Z)`; a booking is included when `start < dayEnd && end > dayStart`. A booking ending exactly at `00:00Z` is not on the next day.
- **Explicit offsets.** Request times need `Z` or an offset (`+02:00`); a time without one is rejected with 400.

The time limits come from the `Bookings` section of `src/MeetingRoomBooking.Api/appsettings.json` and can be overridden with environment variables (`Bookings__MaxDuration=04:00:00`). The values are validated on startup: the app does not start if `MinDuration` is not less than `MaxDuration`.

| Setting | Default | Meaning |
|---|---|---|
| `Bookings:MinDuration` | `00:15:00` | Shortest allowed booking |
| `Bookings:MaxDuration` | `08:00:00` | Longest allowed booking |
| `Bookings:BookingHorizon` | `90.00:00:00` | How far ahead `start` may be |
| `Bookings:ExpirySweepInterval` | `00:01:00` | How often overdue pending bookings are expired in the background |
| `Payments:PendingTimeout` | `00:15:00` | How long a booking of a paid room waits for payment |

### Booking lifecycle

| Status | Meaning | Holds the slot |
|---|---|---|
| `PendingPayment` | Paid room, waiting for payment until `paymentDueAtUtc` | yes |
| `Confirmed` | Free room, or paid room after successful payment: the only confirmed reservation | yes |
| `Cancelled` | Cancelled by the owner or an admin | no |
| `PaymentFailed` | The payment failed | no |
| `Expired` | Not paid before `paymentDueAtUtc` | no |

Allowed transitions: `PendingPayment → Confirmed | PaymentFailed | Expired | Cancelled` and `Confirmed → Cancelled`. Any other change returns 409. The payment itself (provider, notifications) is not implemented yet, so for now a pending booking leaves `PendingPayment` only by expiry or cancel.

**Expiry.** A background service expires overdue pending bookings every `Bookings:ExpirySweepInterval`. The exclusion constraint cannot compare with the current time, so creating a booking also first expires the overdue pending bookings of the same room: a stale pending booking never blocks a new one. Known limitation: between sweeps, `GET` may still show an overdue booking as `PendingPayment` for up to one interval.

The migration that introduced this lifecycle renamed the Day 1 `Active` status to `Confirmed`.

## Errors

Every error is [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457): 400 invalid input, 401 missing, invalid or expired token or wrong credentials, 403 action on another user's booking, 404 unknown room or booking (or another user's booking requested by id), 409 overlap, already cancelled, already started, a status change not allowed in the current status (for example cancelling an expired booking), changed by a concurrent request or email already registered, 500 unexpected error (no internal details). Without a token, an unknown route also returns 401 rather than 404, so anonymous callers cannot probe which routes exist. Validation errors list problems per field:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "end": ["The End field is required."],
    "start": ["The Start field is required."],
    "title": ["The Title field is required."]
  },
  "traceId": "00-cf244d02824941fee7a599c681006762-74d6bd0799a441fa-00"
}
```

Other errors carry a `detail` message, for example `"The room is already booked or held for payment for part of the requested time range."`.

## Tests

Integration tests in `tests/MeetingRoomBooking.Api.IntegrationTests` call the real API (`WebApplicationFactory<Program>`) backed by PostgreSQL in Testcontainers. The API's `TimeProvider` is replaced with a test clock fixed at `2026-12-01T00:00Z`, so the hard-coded dates in the tests stay in the future whatever the real date is. Tests authenticate as the seeded users through the real login endpoint; token lifetime is checked against the same test clock. The background expiry worker is set to a one-day interval so it never runs during a test; expiry tests run the same sweep directly.

| Test | What it checks |
|---|---|
| `CreateBooking_OverlappingConfirmedBooking_Returns409_BackToBackBooking_Returns201` | Creating a booking returns 201 with `Location`. An overlapping booking (sent with a `+02:00` offset) returns 409 ProblemDetails. A back-to-back booking returns 201. |
| `CreateBooking_InvalidInput_Returns400ValidationProblemDetails` | Invalid input returns 400 ValidationProblemDetails with the right error key: `end` equal to `start`, `end` before `start`, empty title, whitespace title, time without offset. |
| `GetRoomSchedule_BookingSpanningMidnight_AppearsOnBothDaysOrderedByStart` | The schedule uses UTC days. A booking across midnight appears on both days, a booking that ends at `00:00Z` does not appear on the next day, results are ordered by start, and bookings of other rooms are excluded. |
| `CancelBooking_RemovesFromScheduleKeepsRecordAndFreesSlot` | Cancelling a booking removes it from the schedule, and the record stays with `Cancelled` status. A second cancel returns 409, and the same slot can be booked again. |
| `CreateBooking_OutsideTimeLimits_Returns400ValidationProblemDetails` | Start in the past, a 10-minute and a 9-hour booking, and a start beyond the 90-day horizon return 400 with the right error key. |
| `CancelBooking_AfterStart_Returns409AndKeepsBooking` | After the clock moves past the start, cancel returns 409 and the booking stays confirmed. |
| `CancelBooking_ConcurrentRequests_ExactlyOneSucceeds` | Ten parallel cancels of one booking: exactly one returns 200, the rest return 409 ProblemDetails, and the booking ends up `Cancelled`. |
| `GetRooms_WithoutToken_Returns401ProblemDetails`, `GetRooms_WithInvalidToken_Returns401` | Without a token, or with a malformed one, the API returns 401 ProblemDetails. |
| `Login_ValidCredentials_ReturnsTokenThatGrantsAccess` | Login (email in any letter case) returns a token with a one-hour expiry that opens `GET /api/rooms`. |
| `Login_InvalidCredentials_ReturnsSame401` | A wrong password and an unknown email return the same 401 ProblemDetails. |
| `GetCurrentUser_ReturnsUserFromToken` | `GET /api/users/me` returns the user from the token, including the `Admin` role. |
| `Request_WithExpiredToken_Returns401` | After the clock passes the token's expiry, requests return 401. |
| `Register_NewUser_Returns201AndUserCanLogIn` | Register returns 201 with `Location`, normalizes the email, trims the display name, assigns the `User` role, and the new user can log in. |
| `Register_EmailAlreadyRegisteredInAnyCase_Returns409` | Registering an existing email in another letter case returns 409. |
| `Register_InvalidInput_Returns400ValidationProblemDetails` | Invalid email, short password and blank display name return 400 with the right error key. |
| `CancelBooking_ByAnotherUser_Returns403AndKeepsBooking` | Bob cannot cancel Alice's booking: 403 ProblemDetails, and the booking stays confirmed. |
| `GetBooking_ByAnotherUser_Returns404` | Bob gets 404 ProblemDetails for Alice's booking by id. |
| `Admin_CanViewAndCancelAnotherUsersBooking` | An admin can view and cancel Alice's booking. |
| `RoomSchedule_ShowsEveryonesBookingsWithIsMineAndNoOwnerData` | Bob sees Alice's booking in the schedule with `isMine: false` and his own with `isMine: true`; the response has no emails or owner fields. |
| `CreateBooking_OwnerIdInBody_IsIgnored` | An `ownerId` in the request body does not change the owner: the booking belongs to the caller. |
| `GetMine_ReturnsOnlyOwnBookingsUpcomingFirstThenPastLatestFirst` | `GET /api/bookings/mine` returns only the caller's bookings, upcoming by start, then past from the latest. |
| `GetRooms_ShowsPriceOfPaidRoomsOnly` | Only the seeded paid room has `isPaid: true` and a price; free rooms have `pricePerHourEur: null`. |
| `CreateBooking_FreeRoom_IsConfirmedWithoutPaymentDeadline` | A booking of a free room is `Confirmed` with no `paymentDueAtUtc`. |
| `CreateBooking_PaidRoom_IsPendingPaymentAndHoldsTheSlot` | A booking of a paid room is `PendingPayment` due 15 minutes after creation, shows in the schedule with its status, and an overlapping booking returns 409. |
| `CreateBooking_AfterPaymentDeadline_ExpiresStalePendingBookingAndTakesTheSlot` | After the payment deadline, another user can book the same slot without waiting for the sweep, and the stale booking becomes `Expired`. |
| `ExpirySweep_ExpiresOnlyBookingsWhosePaymentIsOverdue` | The sweep expires an overdue pending booking and leaves one that is not due yet; the expired booking leaves the schedule. |
| `CancelBooking_PendingPayment_FreesSlot_ExpiredBooking_Returns409` | A pending booking can be cancelled and its slot booked again; cancelling an expired booking returns 409. |

### Run the tests

```bash
dotnet test
```

Docker must be running; no database setup is needed. One PostgreSQL container serves the whole run, and before each test the bookings and registered (non-seeded) users are deleted and the clock is reset, so the tests are independent.

The client has unit tests for UTC date handling and error messages: `cd client && npm test -- --watch=false`.

## AI usage

The project was implemented with Claude Code. Every prompt used is listed in chronological order in [PROMPTS.md](PROMPTS.md).
