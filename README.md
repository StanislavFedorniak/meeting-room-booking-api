# Meeting Room Booking API

[![CI](https://github.com/StanislavFedorniak/meeting-room-booking-api/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/StanislavFedorniak/meeting-room-booking-api/actions/workflows/ci.yml)

A small ASP.NET Core Web API for booking meeting rooms. It lists rooms, shows a room's schedule for a UTC date, creates bookings without overlaps and cancels bookings while keeping their history.

- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Getting started](#getting-started)
- [API reference](#api-reference)
- [Booking rules](#booking-rules)
- [Errors](#errors)
- [Tests](#tests)
- [CI](#ci)
- [Project structure](#project-structure)

## Tech stack

- .NET 10, ASP.NET Core Web API with controllers
- PostgreSQL 18, EF Core 10 with Npgsql; migrations and seed data in code
- OpenAPI document from `Microsoft.AspNetCore.OpenApi`, browsed with Swagger UI
- xUnit v3, `WebApplicationFactory`, Testcontainers for PostgreSQL
- Docker Compose, GitHub Actions
- Client: Angular 22, Bootstrap 5.3, Vitest, angular-eslint

## Architecture

The solution has four layers. Dependencies point inward: the business rules do not know about EF Core or HTTP.

| Project | Responsibility | References |
|---|---|---|
| `MeetingRoomBooking.Core` | Entities (`Room`, `Booking`), `BookingStatus`, domain exceptions, repository interfaces | nothing |
| `MeetingRoomBooking.Services` | Booking rules and application services (`IRoomService`, `IBookingService`) | Core |
| `MeetingRoomBooking.Data` | `BookingDbContext`, entity configurations, migrations, seed data, repository implementations | Core, EF Core |
| `MeetingRoomBooking.Api` | Controllers, request/response DTOs, mapping, ProblemDetails, DI composition, OpenAPI | Services; Data only for DI registration |

A request goes through these steps:

1. A controller binds and validates the request DTO and maps it to a service input.
2. The service applies the booking rules and works with data through repository interfaces from Core.
3. The repositories in Data talk to PostgreSQL.
4. Domain exceptions (`NotFoundException`, `ConflictException`, `DomainValidationException`) are turned into ProblemDetails responses by a single `IExceptionHandler` in Api.

## Getting started

### Prerequisites

- [Docker](https://docs.docker.com/get-docker/) with Docker Compose. It is needed to run the app with Compose and to run the tests.
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (version pinned in `global.json`). It is needed only to run the API or the tests outside Docker.
- [Node.js 24](https://nodejs.org/) with npm. It is needed only for the client.

### Option A: run everything in Docker

```bash
docker compose up -d --build
```

This starts two containers:

- `db`: PostgreSQL 18 on `localhost:5432`, with a healthcheck.
- `api`: the API on `http://localhost:5080`. It starts after the database is healthy.

Open:

- Swagger UI: http://localhost:5080/swagger
- OpenAPI document: http://localhost:5080/openapi/v1.json

### Option B: database in Docker, API with `dotnet run`

```bash
docker compose up -d db
dotnet run --project src/MeetingRoomBooking.Api
```

The API listens on `http://localhost:5080` and opens Swagger UI. The connection string for this mode is in `src/MeetingRoomBooking.Api/appsettings.Development.json`.

### Client

The client is a single Angular screen: choose a room and a UTC date, see that day's active bookings and book the room. Start the API first (option A or B above), then:

```bash
cd client
npm ci
npm start
```

Open http://localhost:4200. The selected room and date are kept in the URL (`/?roomId=2&date=2026-12-10`), so a reload or a shared link opens the same schedule. Times are shown in UTC, with the browser's local time below them.

To book the selected room, fill in the "New booking" form: title, start and end. **Start and end are entered in UTC**, the same as the schedule date. By default they are 09:00–10:00 on the selected day. Create a booking that spans midnight by setting the end on the next day.

- The form checks the same rules as the API before sending: the title is required, cannot be blank and is at most 200 characters, and the end must be after the start. **Book room** stays disabled while the form is invalid or a request is in progress.
- Validation errors returned by the API (400) are shown under the matching field. Other errors are shown above the form as one message: an overlap with an active booking (409), an unknown room (404) or an unreachable API.
- A new booking that falls on the selected UTC day is added to the schedule immediately, without reloading it. If it is on another day, the confirmation names that day.

The client calls the API at `http://localhost:5080` (set in `client/src/environments/environment.ts`). The API allows this origin through CORS: the allowed origins are listed under `Cors:AllowedOrigins` in `src/MeetingRoomBooking.Api/appsettings.Development.json`. No other origin is allowed.

Client commands, run in `client/`:

| Command | What it does |
|---|---|
| `npm run lint` | ESLint (angular-eslint) |
| `npm run build` | Production build into `client/dist/` |
| `npm test -- --watch=false` | Unit tests (Vitest) for UTC date handling, API error messages and per-field validation errors |

### Database

You do not need to set up the database by hand:

- On startup in the `Development` environment, the API applies EF Core migrations. Both options above run in `Development`; the Compose file sets it through `ASPNETCORE_ENVIRONMENT`.
- The migrations create the schema, the `btree_gist` extension and the exclusion constraint described under [Booking rules](#booking-rules). They also seed three rooms:

| Id | Name | Capacity |
|---|---|---|
| 1 | Orion | 4 |
| 2 | Vega | 8 |
| 3 | Andromeda | 16 |

Outside `Development`, migrations are not applied automatically and Swagger UI is disabled.

The connection string comes from configuration under `ConnectionStrings:Default`. In Docker Compose it is set with the `ConnectionStrings__Default` environment variable.

### Stop and clean up

```bash
docker compose down      # stop the containers, keep the data
docker compose down -v   # stop the containers and delete the database volume
```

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

Validation:

- all fields are required;
- `roomId` must be a positive number;
- `title` cannot be empty or whitespace, and is at most 200 characters (leading and trailing spaces are trimmed);
- `start` and `end` need an explicit offset (`Z` or, for example, `+02:00`) and are stored in UTC.

Response `201 Created` with `Location: /api/bookings/1`:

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

The response is a list of bookings in the same shape as above. It includes bookings that only partly overlap the day. For example, a booking from `2026-12-10T23:00:00Z` to `2026-12-11T01:00:00Z` is returned for both `2026-12-10` and `2026-12-11`:

```json
[
  {
    "id": 3,
    "roomId": 1,
    "title": "Release night",
    "startUtc": "2026-12-10T23:00:00Z",
    "endUtc": "2026-12-11T01:00:00Z",
    "status": "Active",
    "createdAtUtc": "2026-12-08T13:47:09.976066Z",
    "cancelledAtUtc": null
  }
]
```

### Cancel a booking

```http
POST /api/bookings/1/cancel
```

Response `200 OK` with the updated booking:

```json
{
  "id": 1,
  "roomId": 1,
  "title": "Sprint planning",
  "startUtc": "2026-12-10T09:00:00Z",
  "endUtc": "2026-12-10T10:00:00Z",
  "status": "Cancelled",
  "createdAtUtc": "2026-12-08T13:47:09.680157Z",
  "cancelledAtUtc": "2026-12-08T13:47:10.2152544Z"
}
```

Cancel is a `POST` to a sub-resource rather than `DELETE`, because the booking is not deleted: it changes state and stays readable through `GET /api/bookings/{id}`.

## Booking rules

- **End after start.** `end` must be strictly after `start`; otherwise the API returns 400.
- **No overlaps.** Bookings are half-open intervals `[start, end)`. Two bookings of the same room overlap when `a.start < b.end && b.start < a.end`. An overlapping booking returns 409.
- **Back-to-back is allowed.** A booking may start exactly when another one ends (10:00–11:00 after 09:00–10:00).
- **Only active bookings count.** Cancelled bookings take no part in the overlap check, so their slot can be booked again.
- **Safe under concurrent requests.** The service checks for overlaps first, to return a clear error in the normal case. PostgreSQL then enforces the rule as the final guard with an exclusion constraint:

  ```sql
  EXCLUDE USING gist ("RoomId" WITH =, tstzrange("StartUtc", "EndUtc", '[)') WITH &&)
  WHERE ("Status" = 'Active')
  ```

  If two requests pass the service check at the same time, the database rejects the second one (SQLSTATE `23P01`), and the API returns the same 409.
- **UTC days.** The schedule for `date` uses the window `[date 00:00Z, date+1 00:00Z)`. A booking is included when `start < dayEnd && end > dayStart`, so bookings that cross midnight show up on both days. A booking that ends exactly at `00:00Z` does not show up on the next day.
- **No guessing of time zones.** A time without an offset (`2026-12-10T10:00:00`) is rejected with 400 instead of being treated as UTC or local time.
- **Cancel is soft.** The booking gets `status = Cancelled` and `cancelledAtUtc`; the row is never deleted. Cancelling an unknown booking returns 404. Cancelling an already cancelled booking returns **409**, so the client knows the booking was not active.

## Errors

Every error uses one format: [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457) with `Content-Type: application/problem+json`.

| Status | When |
|---|---|
| 400 | Invalid input: missing or empty field, title too long, `end` ≤ `start`, time without offset, malformed or missing `date` |
| 404 | Unknown room or booking |
| 409 | Overlap with an active booking; cancelling an already cancelled booking |
| 500 | Unexpected error; the response contains no internal details |

Validation errors (400) list the problems per field in `errors`:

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

If the JSON body itself cannot be read, for example because a time has no offset, the error key is the JSON path (`$.start`), and other fields are not validated in that request.

Other errors carry a `detail` message:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The room already has an active booking that overlaps the requested time range.",
  "traceId": "00-cc6a14a4cce5c9aca2b40b2d91f3b63a-059752dab0095f1e-00"
}
```

## Tests

The project has four integration tests in `tests/MeetingRoomBooking.Api.IntegrationTests`. Each test sends HTTP requests to the real API (`WebApplicationFactory<Program>`) backed by a real PostgreSQL database in a Testcontainers container.

| Test | What it checks |
|---|---|
| `CreateBooking_OverlappingActiveBooking_Returns409_BackToBackBooking_Returns201` | Creating a booking returns 201 with `Location`. An overlapping booking (sent with a `+02:00` offset) returns 409 ProblemDetails. A back-to-back booking returns 201. |
| `CreateBooking_InvalidInput_Returns400ValidationProblemDetails` | Invalid input returns 400 ValidationProblemDetails with the right error key: `end` equal to `start`, `end` before `start`, empty title, whitespace title, time without offset. |
| `GetRoomSchedule_BookingSpanningMidnight_AppearsOnBothDaysOrderedByStart` | The schedule uses UTC days. A booking across midnight appears on both days, a booking that ends at `00:00Z` does not appear on the next day, results are ordered by start, and bookings of other rooms are excluded. |
| `CancelBooking_RemovesFromScheduleKeepsRecordAndFreesSlot` | Cancelling a booking removes it from the schedule, and the record stays with `Cancelled` status. A second cancel returns 409, and the same slot can be booked again. |

The validation test is one `[Theory]` with five input cases, so the test runner reports 8 test cases for the 4 tests.

### Run the tests

Docker must be running. No database setup is needed.

```bash
dotnet test
```

- One PostgreSQL container is started for the whole test run.
- The API applies the migrations once, on startup.
- The `Bookings` table is cleared before each test, so the tests do not depend on each other.

## CI

GitHub Actions ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) runs on every push to `main` and on every pull request, on `ubuntu-latest`:

1. `dotnet restore`
2. `dotnet build --configuration Release` (warnings are treated as errors)
3. `dotnet format --verify-no-changes`
4. `dotnet test`, including the integration tests with Testcontainers

A separate `client` job runs in `client/`: `npm ci`, `npm run lint`, `npm run build`, `npm test`.

## Project structure

```text
.
├── src/
│   ├── MeetingRoomBooking.Core/          # entities, enums, domain exceptions, repository interfaces
│   ├── MeetingRoomBooking.Services/      # booking rules and application services
│   ├── MeetingRoomBooking.Data/          # DbContext, configurations, migrations, repositories
│   └── MeetingRoomBooking.Api/           # controllers, DTOs, error handling, Program.cs
├── tests/
│   └── MeetingRoomBooking.Api.IntegrationTests/
├── client/                               # Angular client
│   └── src/app/
│       ├── core/                         # models, API services, tokens, utils
│       └── features/schedule/            # schedule screen and its components
├── .github/workflows/ci.yml
├── Dockerfile                            # multi-stage build of the API image
├── docker-compose.yml                    # db + api
├── Directory.Build.props                 # shared build settings (nullable, warnings as errors)
├── Directory.Packages.props              # central package versions
└── global.json                           # pinned .NET SDK
```
