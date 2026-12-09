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

Four layers; dependencies point inward, so the booking rules do not know about EF Core or HTTP.

| Project | Responsibility | References |
|---|---|---|
| `MeetingRoomBooking.Core` | Entities (`Room`, `Booking`), `BookingStatus`, domain exceptions, repository interfaces | nothing |
| `MeetingRoomBooking.Services` | Booking rules and application services (`IRoomService`, `IBookingService`) | Core |
| `MeetingRoomBooking.Data` | `BookingDbContext`, entity configurations, migrations, seed data, repository implementations | Core, EF Core |
| `MeetingRoomBooking.Api` | Controllers, request/response DTOs, mapping, ProblemDetails, DI composition, OpenAPI | Services; Data only for DI registration |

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

### Client (optional)

One Angular screen: choose a room and a UTC date, view the schedule, create a booking and see API errors. Start the API first, then:

```bash
cd client
npm ci
npm start
```

Open http://localhost:4200. Booking start and end are entered in UTC, the same as the schedule date.

## API reference

All times are in UTC. Request times must be ISO 8601 with an explicit offset or `Z`.

| Method | Route | Description | Success | Errors |
|---|---|---|---|---|
| `GET` | `/api/rooms` | List rooms, ordered by name | 200 | — |
| `GET` | `/api/rooms/{roomId}/bookings?date=YYYY-MM-DD` | Active bookings of a room that overlap the UTC day, ordered by start | 200 | 400, 404 |
| `GET` | `/api/bookings/{id}` | Get a booking, including a cancelled one | 200 | 404 |
| `POST` | `/api/bookings` | Create a booking | 201 + `Location` | 400, 404, 409 |
| `POST` | `/api/bookings/{id}/cancel` | Cancel a booking | 200 | 404, 409 |

### List rooms

```http
GET /api/rooms
```

```json
[
  { "id": 3, "name": "Andromeda", "capacity": 16 },
  { "id": 1, "name": "Orion", "capacity": 4 },
  { "id": 2, "name": "Vega", "capacity": 8 }
]
```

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

All fields are required; `title` is trimmed, not blank, at most 200 characters. Response `201 Created` with `Location: /api/bookings/1`:

```json
{
  "id": 1,
  "roomId": 1,
  "title": "Sprint planning",
  "startUtc": "2026-12-10T09:00:00Z",
  "endUtc": "2026-12-10T10:00:00Z",
  "status": "Active",
  "createdAtUtc": "2026-12-08T13:47:09.680157Z",
  "cancelledAtUtc": null
}
```

### Room schedule for a UTC date

```http
GET /api/rooms/1/bookings?date=2026-12-11
```

Returns a list of bookings in the same shape, including those that only partly overlap the day: a booking from `2026-12-10T23:00Z` to `2026-12-11T01:00Z` is returned for both dates.

### Cancel a booking

```http
POST /api/bookings/1/cancel
```

Returns `200 OK` with the booking in `Cancelled` status and `cancelledAtUtc` set. It is a `POST` rather than `DELETE` because the record is kept.

## Booking rules

- **End after start**, otherwise 400.
- **Time limits**, otherwise 400: `start` is not in the past (error key `start`), at most 90 days ahead (`start`); the duration is from 15 minutes to 8 hours (`end`).
- **No overlaps** between active bookings of one room, otherwise 409. Bookings are half-open intervals `[start, end)`, so **back-to-back is allowed** (10:00–11:00 after 09:00–10:00).
- **Cancelled bookings free their slot**: they take no part in the overlap check. Cancel is soft: the row stays with `status = Cancelled`. Cancelling twice returns 409. A booking that has already started cannot be cancelled (409), so history is not rewritten.
- **Safe under concurrent requests.** Besides the service check, PostgreSQL enforces the rule with an exclusion constraint; a violation (SQLSTATE `23P01`) also returns 409:

  ```sql
  EXCLUDE USING gist ("RoomId" WITH =, tstzrange("StartUtc", "EndUtc", '[)') WITH &&)
  WHERE ("Status" = 'Active')
  ```

  Status changes (cancel) use optimistic concurrency with PostgreSQL's `xmin` as the row version: when two requests change the same booking at once, the first one wins and the other gets 409 instead of silently overwriting it.

- **UTC days.** The schedule for `date` covers `[date 00:00Z, date+1 00:00Z)`; a booking is included when `start < dayEnd && end > dayStart`. A booking ending exactly at `00:00Z` is not on the next day.
- **Explicit offsets.** Request times need `Z` or an offset (`+02:00`); a time without one is rejected with 400.

The time limits come from the `Bookings` section of `src/MeetingRoomBooking.Api/appsettings.json` and can be overridden with environment variables (`Bookings__MaxDuration=04:00:00`). The values are validated on startup: the app does not start if `MinDuration` is not less than `MaxDuration`.

| Setting | Default | Meaning |
|---|---|---|
| `Bookings:MinDuration` | `00:15:00` | Shortest allowed booking |
| `Bookings:MaxDuration` | `08:00:00` | Longest allowed booking |
| `Bookings:BookingHorizon` | `90.00:00:00` | How far ahead `start` may be |

## Errors

Every error is [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457): 400 invalid input, 404 unknown room or booking, 409 overlap, already cancelled, already started or changed by a concurrent request, 500 unexpected error (no internal details). Validation errors list problems per field:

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

Other errors carry a `detail` message, for example `"The room already has an active booking that overlaps the requested time range."`.

## Tests

Integration tests in `tests/MeetingRoomBooking.Api.IntegrationTests` call the real API (`WebApplicationFactory<Program>`) backed by PostgreSQL in Testcontainers. The API's `TimeProvider` is replaced with a test clock fixed at `2026-12-01T00:00Z`, so the hard-coded dates in the tests stay in the future whatever the real date is.

| Test | What it checks |
|---|---|
| `CreateBooking_OverlappingActiveBooking_Returns409_BackToBackBooking_Returns201` | Creating a booking returns 201 with `Location`. An overlapping booking (sent with a `+02:00` offset) returns 409 ProblemDetails. A back-to-back booking returns 201. |
| `CreateBooking_InvalidInput_Returns400ValidationProblemDetails` | Invalid input returns 400 ValidationProblemDetails with the right error key: `end` equal to `start`, `end` before `start`, empty title, whitespace title, time without offset. |
| `GetRoomSchedule_BookingSpanningMidnight_AppearsOnBothDaysOrderedByStart` | The schedule uses UTC days. A booking across midnight appears on both days, a booking that ends at `00:00Z` does not appear on the next day, results are ordered by start, and bookings of other rooms are excluded. |
| `CancelBooking_RemovesFromScheduleKeepsRecordAndFreesSlot` | Cancelling a booking removes it from the schedule, and the record stays with `Cancelled` status. A second cancel returns 409, and the same slot can be booked again. |
| `CreateBooking_OutsideTimeLimits_Returns400ValidationProblemDetails` | Start in the past, a 10-minute and a 9-hour booking, and a start beyond the 90-day horizon return 400 with the right error key. |
| `CancelBooking_AfterStart_Returns409AndKeepsBooking` | After the clock moves past the start, cancel returns 409 and the booking stays active. |
| `CancelBooking_ConcurrentRequests_ExactlyOneSucceeds` | Ten parallel cancels of one booking: exactly one returns 200, the rest return 409 ProblemDetails, and the booking ends up `Cancelled`. |

### Run the tests

```bash
dotnet test
```

Docker must be running; no database setup is needed. One PostgreSQL container serves the whole run, and the `Bookings` table is cleared and the clock is reset before each test so the tests are independent.

The client has unit tests for UTC date handling and error messages: `cd client && npm test -- --watch=false`.

## AI usage

The project was implemented with Claude Code. Every prompt used is listed in chronological order in [PROMPTS.md](PROMPTS.md).
