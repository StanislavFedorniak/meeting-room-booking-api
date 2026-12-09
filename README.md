# Meeting Room Booking API

[![CI](https://github.com/StanislavFedorniak/meeting-room-booking-api/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/StanislavFedorniak/meeting-room-booking-api/actions/workflows/ci.yml)

A small ASP.NET Core Web API for booking meeting rooms. It lists rooms, shows a room's schedule for a UTC date, creates bookings without overlaps and cancels bookings while keeping their history.

Users log in and get a JWT; every booking has an owner, and only the owner or an admin can change it. Some rooms are paid: their bookings wait for payment through a pluggable payment provider (a mock one for local runs) and expire when not paid in time. The amount can be entered in any currency and is converted to EUR with rates from Frankfurter.

## Quick start

```bash
# in the repository root
docker compose up -d --build   # PostgreSQL + API; migrations and seed run on startup
dotnet test                    # integration tests (Docker must be running)

# in client/
npm ci
npm start                      # optional UI
```

Swagger UI: http://localhost:5080/swagger, client: http://localhost:4200. Log in as `alice@example.com` / `Password123!` (see [Authentication](#authentication)); a full paid booking from the command line is in [Paid booking walkthrough](#paid-booking-walkthrough).

## Tech stack

- .NET 10, ASP.NET Core Web API with controllers
- PostgreSQL 18, EF Core 10 with Npgsql; migrations and seed data in code
- OpenAPI document from `Microsoft.AspNetCore.OpenApi`, browsed with Swagger UI
- Exchange rates from [Frankfurter](https://frankfurter.dev/) through a typed `HttpClient` with `Microsoft.Extensions.Http.Resilience` (timeouts, retries, circuit breaker)
- Payments through a provider abstraction; a mock provider with HMAC-signed notifications for local runs and tests
- xUnit v3, `WebApplicationFactory`, Testcontainers for PostgreSQL
- Docker Compose, GitHub Actions (build, format check, tests)
- Optional client: Angular 22, Bootstrap 5.3

## Architecture

Layers; dependencies point inward, so the booking rules do not know about EF Core, HTTP or external libraries.

| Project | Responsibility | References |
|---|---|---|
| `MeetingRoomBooking.Core` | Entities (`Room`, `Booking`, `User`, `Payment`), enums, domain exceptions, repository interfaces, ports for external services (`IPasswordHasher`, `IExchangeRateProvider`, `IPaymentProvider`) | nothing |
| `MeetingRoomBooking.Services` | Booking, pricing, payment, authentication and user rules (`IRoomService`, `IBookingService`, `ICurrencyConverter`, `IPaymentService`, `IAuthService`, `IUserService`) | Core |
| `MeetingRoomBooking.Data` | `BookingDbContext`, entity configurations, migrations, seed data, repository implementations | Core, EF Core |
| `MeetingRoomBooking.Integrations` | Adapters for the Core ports: password hashing with ASP.NET Core Identity's `PasswordHasher<T>`, exchange rates from Frankfurter, the mock payment provider | Core |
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

No manual setup. In `Development` (both options above) the API applies EF Core migrations on startup. They create the schema, the `btree_gist` extension, the overlap constraint (see [Booking rules](#booking-rules)) and seed four rooms:

| Id | Name | Capacity | Price per hour |
|---|---|---|---|
| 1 | Orion | 4 | free |
| 2 | Vega | 8 | free |
| 3 | Andromeda | 16 | free |
| 4 | Sirius | 10 | 25.00 EUR |

The connection string is `ConnectionStrings:Default` in `src/MeetingRoomBooking.Api/appsettings.Development.json` (see [Configuration](#configuration)).

In `Development` the API also adds test users if they are missing (see [Authentication](#authentication)). They are created at startup, not by a migration, so accounts with known passwords never reach a non-development database.

### Client (optional)

One Angular screen: choose a room and a UTC date, view the schedule, create a booking and see API errors. Start the API first, then:

```bash
cd client
npm ci
npm start
```

Open http://localhost:4200 and log in with one of the [test users](#authentication), for example `alice@example.com` / `Password123!`. Booking start and end are entered in UTC, the same as the schedule date.

- The schedule needs a login; opening it without one leads to the login screen, which then returns to the page you asked for.
- The access token is kept in the browser's `sessionStorage`: it survives a page reload, but not closing the tab. Every API request carries it as a bearer token; when the API answers 401 (expired or invalid token) the client forgets the session and shows the login screen. "Log out" in the header forgets the token.
- The schedule shows each booking's status and marks your own bookings with "Yours". Only your own bookings have a Cancel button; the API still checks ownership and its 403/409 errors are shown.
- The room list shows each room's price per hour, or "free". For a paid room (Sirius) the form also asks for the amount you pay and its currency, and shows the price of the selected time in EUR. Conversion errors (amount below the price, unsupported currency) appear under the fields; an unavailable exchange-rate service (503) appears above the form.
- A booking of a paid room appears as "Pending payment" with the time it must be paid by. Your pending bookings have "Pay (mock)" and "Fail payment (mock)" buttons: they call the mock provider's `simulate` endpoint (`Development` only) and update the row. A paid booking turns "Confirmed"; a failed one leaves the schedule, because its slot is free again, and a message says so.

## Authentication

Every endpoint except login, register and payment provider notifications requires a JWT access token: `Authorization: Bearer <token>`. Without a valid token the API returns 401 ProblemDetails. The API issues the tokens itself; there is no external identity provider.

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

With curl, log in and keep the token in a variable:

```bash
TOKEN=$(curl -s -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"alice@example.com","password":"Password123!"}' | jq -r .accessToken)

curl -s http://localhost:5080/api/rooms -H "Authorization: Bearer $TOKEN"
```

## API reference

All times are in UTC. Request times must be ISO 8601 with an explicit offset or `Z`. Every endpoint except login, register and payment notifications also returns 401 without a valid token.

| Method | Route | Description | Success | Errors |
|---|---|---|---|---|
| `POST` | `/api/auth/login` | Log in and get an access token (anonymous) | 200 | 400, 401 |
| `POST` | `/api/auth/register` | Register a user with the `User` role (anonymous) | 201 + `Location` | 400, 409 |
| `GET` | `/api/users/me` | The current user | 200 | — |
| `GET` | `/api/rooms` | List rooms with their price, ordered by name | 200 | — |
| `GET` | `/api/rooms/{roomId}/bookings?date=YYYY-MM-DD` | Confirmed and pending-payment bookings of a room that overlap the UTC day, ordered by start | 200 | 400, 404 |
| `GET` | `/api/bookings/mine` | The current user's bookings in any status, upcoming first | 200 | — |
| `GET` | `/api/bookings/{id}` | Get your own booking (any booking for an admin), including a cancelled one | 200 | 404 |
| `POST` | `/api/bookings` | Create a booking owned by the current user | 201 + `Location` | 400, 404, 409, 503 |
| `POST` | `/api/bookings/{id}/cancel` | Cancel your own booking (any booking for an admin) | 200 | 403, 404, 409 |
| `POST` | `/api/payments/{provider}/notifications` | Payment notification from the provider (anonymous, signed) | 200 | 400, 404, 409 |
| `POST` | `/api/payments/{provider}/{reference}/simulate` | Development only: make the mock provider send a signed notification for your payment | 200 | 400, 404, 409 |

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

`roomId`, `title`, `start` and `end` are required; `title` is trimmed, not blank, at most 200 characters. The owner is always the user from the token; an `ownerId` in the body is ignored. Response `201 Created` with `Location: /api/bookings/1`:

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
  "charge": null,
  "payment": null,
  "isMine": true
}
```

A booking of a free room is `Confirmed` at once. A booking of a paid room is created as `PendingPayment` with `paymentDueAtUtc` (creation time + `Payments:PendingTimeout`); `paymentDueAtUtc` is set only while the booking is pending. See [Booking lifecycle](#booking-lifecycle).

A paid room also needs `amount` and `currency`: the amount the user pays, in any supported currency. Converted to EUR, it must cover the price (see [Currency conversion](#currency-conversion)):

```http
POST /api/bookings
Content-Type: application/json

{
  "roomId": 4,
  "title": "Client workshop",
  "start": "2026-12-12T10:00:00Z",
  "end": "2026-12-12T11:00:00Z",
  "amount": 1300,
  "currency": "UAH"
}
```

The response has `status: "PendingPayment"` and a `charge`:

```json
"charge": {
  "priceEur": 25.00,
  "amount": 1300,
  "currency": "UAH",
  "amountEur": 26.55,
  "exchangeRate": 0.020424,
  "exchangeRateDate": "2026-12-09"
}
```

and the `payment` started with the active provider (see [Payments](#payments)):

```json
"payment": {
  "provider": "mock",
  "reference": "mock_318c4cd524f84d9e903559957038942a",
  "status": "Pending",
  "checkoutUrl": "https://payments.mock.local/checkout/mock_318c4cd524f84d9e903559957038942a",
  "completedAtUtc": null
}
```

`payment` is returned by create and `GET /api/bookings/{id}` (the latest payment of the booking); it is `null` for a free booking and in schedule and "mine" lists.

`amount` is from 0.01 to 1,000,000,000 with at most 2 decimals; `currency` is an ISO 4217 code in upper case. For a free room both must be left out (400 otherwise); for a paid room both are required.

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

Allowed transitions: `PendingPayment → Confirmed | PaymentFailed | Expired | Cancelled` and `Confirmed → Cancelled`. Any other change returns 409. A pending booking is confirmed or failed only by a payment notification (see [Payments](#payments)).

**Expiry.** A background service expires overdue pending bookings every `Bookings:ExpirySweepInterval`. The exclusion constraint cannot compare with the current time, so creating a booking also first expires the overdue pending bookings of the same room: a stale pending booking never blocks a new one.

The migration that introduced this lifecycle renamed the Day 1 `Active` status to `Confirmed`.

## Currency conversion

Room prices are in EUR. **Assumption:** for a paid room the user enters the amount they pay, in a currency of their choice; the API converts it to EUR and accepts the booking only when it covers the price.

1. Price: `priceEur = pricePerHourEur × duration in hours`, rounded to 2 decimals (1 hour in Sirius = 25.00 EUR).
2. Rate: EUR needs no external call (rate `1`, today's UTC date). Any other currency goes to the exchange-rate provider, which returns how many EUR one unit is worth and the date of that rate.
3. Conversion: `amountEur = amount × exchangeRate`, rounded to 2 decimals with banker's rounding (`MidpointRounding.ToEven`). This is the only rounding rule for money and lives in one place (`Money.Round` in Core).
4. `amountEur < priceEur` → 400 (key `amount`) with both amounts in the message.

The booking stores `priceEur`, the original `amount` and `currency`, `amountEur`, `exchangeRate` and `exchangeRateDate`, so the conversion can be reproduced from the stored values. Money columns are `numeric` with fixed precision; the rate is `numeric(20,12)` so that small rates (for example IDR → EUR) are stored without rounding.

**Provider.** The booking service depends on the `IExchangeRateProvider` port; the Frankfurter adapter in Integrations calls `GET https://api.frankfurter.dev/v2/rate/{currency}/EUR`. API v2 is used because v1 has only the ~30 ECB currencies and no UAH. A currency the provider does not know (404/422) → 400 (key `currency`). A timeout, 5xx or malformed response, after the resilience handler's retries, → 503 ProblemDetails, and no booking is created. Provider details are only logged, never returned.

| Setting | Default | Meaning |
|---|---|---|
| `ExchangeRates:BaseUrl` | `https://api.frankfurter.dev/` | Base URL of the Frankfurter API |
| `ExchangeRates:Timeout` | `00:00:05` | Timeout of one attempt; the whole call, retries included, is limited to 3× this value |

## Payments

Creating a booking of a paid room starts a payment with the active provider for the entered `amount` in its original `currency` (the EUR amount is stored alongside). The booking stays `PendingPayment` until the provider reports the result in a notification.

**Provider abstraction.** Booking and payment services depend only on the `IPaymentProvider` port in Core: start a payment (returns a provider reference and a checkout URL) and verify a notification into a provider-independent result (`Succeeded` / `Failed`, reference, amount, currency). Providers are registered as keyed services; `Payments:Provider` selects the one new payments use. Notifications are routed by the `{provider}` segment, so payments started with a previous provider still complete after switching. Adding a provider means adding an adapter in Integrations and changing configuration; booking logic does not change.

**Mock provider** (`mock`, the only one for now). It has no real checkout: `checkoutUrl` is a placeholder. A notification is JSON signed with HMAC-SHA256 of the raw body, hex in the `X-Mock-Signature` header:

```http
POST /api/payments/mock/notifications
Content-Type: application/json
X-Mock-Signature: 5d41c3…

{"reference":"mock_318c…","status":"succeeded","amount":25,"currency":"EUR"}
```

In `Development` the owner (or an admin) can make the mock provider send such a signed notification, which goes through exactly the same processing as one from outside; the client and the tests use this:

```http
POST /api/payments/mock/mock_318c…/simulate
Authorization: Bearer <token>
Content-Type: application/json

{ "outcome": "Succeeded" }
```

It returns the booking afterwards (its `payment` is `null` here; `GET /api/bookings/{id}` shows the payment status). Outside `Development` it returns 404.

**Processing a notification:**

| Notification | Payment | Booking |
|---|---|---|
| Missing or invalid signature, malformed body | — (400, nothing is stored) | — |
| Unknown provider or reference | — (404) | — |
| Success, booking pending and not overdue, same amount and currency | `Succeeded` | `Confirmed` |
| Failure | `Failed` | `PaymentFailed` (frees the slot) |
| Success for a different amount or currency | `RefundRequired` | `PaymentFailed` |
| Success after `paymentDueAtUtc`, or for a cancelled/expired booking | `RefundRequired` | `Expired` (if it was still pending) or unchanged |
| Any notification for a payment that is no longer `Pending` (repeat) | unchanged | unchanged |

**Idempotency.** `(Provider, ProviderReference)` is unique, and only a `Pending` payment changes, so replaying any notification any number of times gives the same final state and returns 200. Every verified notification is recorded in `PaymentNotifications` (outcome, amount, received time, whether it was applied). The payment and booking changes are saved in one transaction, guarded by `xmin` on both rows: if a notification races with a cancel or the expiry sweep, one wins and the other gets 409; the provider's retry is then handled by the rules above.

If the provider cannot start a payment, the booking is marked `PaymentFailed` (its slot is freed) and the API returns 503.

| Setting | Default | Meaning |
|---|---|---|
| `Payments:Provider` | `mock` | Provider new payments are started with |
| `Payments:Mock:SigningKey` | dev key in `appsettings.Development.json` only | HMAC key of mock notifications, at least 32 characters |
| `Payments:Mock:CheckoutBaseUrl` | `https://payments.mock.local/checkout/` | Base of the placeholder checkout URL |

Docker Compose passes the mock key as `Payments__Mock__SigningKey` (or `MOCK_PAYMENTS_SIGNING_KEY` when set). The app does not start without it.

### Paid booking walkthrough

The whole paid flow with curl and [jq](https://jqlang.org/) against a running API in `Development` (bash; in PowerShell use `Invoke-RestMethod` with the same requests). Pick a free slot in the next 90 days; the dates below are examples.

1. Log in as Alice:

   ```bash
   B=http://localhost:5080
   TOKEN=$(curl -s -X POST $B/api/auth/login -H "Content-Type: application/json" \
     -d '{"email":"alice@example.com","password":"Password123!"}' | jq -r .accessToken)
   ```

2. Book the paid room Sirius (id 4) for one hour, paying 25 EUR (or, for example, `"amount": 1300, "currency": "UAH"`, which is converted to EUR):

   ```bash
   BOOKING=$(curl -s -X POST $B/api/bookings -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
     -d '{"roomId":4,"title":"Client workshop","start":"2026-12-14T10:00:00Z","end":"2026-12-14T11:00:00Z","amount":25,"currency":"EUR"}')
   echo "$BOOKING" | jq '{id, status, paymentDueAtUtc, charge, payment}'
   ID=$(echo "$BOOKING" | jq -r .id); REF=$(echo "$BOOKING" | jq -r .payment.reference)
   ```

   `status` is `PendingPayment`, `paymentDueAtUtc` is 15 minutes later, and `payment` has `status: "Pending"` and the mock reference. The slot is now held: the room schedule shows the booking, and an overlapping booking gets 409.

3. Pay: make the mock provider send a signed success notification (use `"Failed"` to see the failure path):

   ```bash
   curl -s -X POST $B/api/payments/mock/$REF/simulate -H "Authorization: Bearer $TOKEN" \
     -H "Content-Type: application/json" -d '{"outcome":"Succeeded"}' | jq .status   # "Confirmed"
   ```

4. Check the result, then repeat step 3: the duplicate notification returns 200 and changes nothing.

   ```bash
   curl -s $B/api/bookings/$ID -H "Authorization: Bearer $TOKEN" | jq '{status, payment}'
   ```

   The booking is `Confirmed`, the payment `Succeeded` with `completedAtUtc`. With `"Failed"` instead, the booking is `PaymentFailed` and the slot is free again. Without paying, the booking becomes `Expired` within `Payments:PendingTimeout` plus one sweep interval.

5. Optionally clean up: `curl -s -X POST $B/api/bookings/$ID/cancel -H "Authorization: Bearer $TOKEN"`.

The same steps work in Swagger UI: **Authorize** with the token from login, then call the endpoints in the same order.

## Configuration

Defaults are in `src/MeetingRoomBooking.Api/appsettings.json`; `appsettings.Development.json` adds the local connection string, the dev-only signing keys and CORS. Any key can be overridden with an environment variable, using `__` for `:` (`Payments__PendingTimeout=00:05:00`). The `Jwt`, `Bookings`, `Payments` and `ExchangeRates` sections are validated on startup, so a missing key or an invalid value stops the app with a clear error instead of failing at the first request.

| Key | Described in |
|---|---|
| `ConnectionStrings:Default` | [Database](#database) |
| `Jwt:SigningKey`, `Jwt:Issuer`, `Jwt:Audience`, `Jwt:AccessTokenLifetime` | [Authentication](#authentication) |
| `Bookings:MinDuration`, `Bookings:MaxDuration`, `Bookings:BookingHorizon`, `Bookings:ExpirySweepInterval` | [Booking rules](#booking-rules) |
| `Payments:PendingTimeout` | [Booking rules](#booking-rules) |
| `Payments:Provider`, `Payments:Mock:SigningKey`, `Payments:Mock:CheckoutBaseUrl` | [Payments](#payments) |
| `ExchangeRates:BaseUrl`, `ExchangeRates:Timeout` | [Currency conversion](#currency-conversion) |
| `Cors:AllowedOrigins` | Origins allowed to call the API from a browser; `http://localhost:4200` (the client) in `Development`, none otherwise |

Outside `Development`, `ConnectionStrings:Default`, `Jwt:SigningKey` and `Payments:Mock:SigningKey` must come from the environment. Docker Compose runs the API in `Development` and sets the first three through environment variables (see `docker-compose.yml`).

`Development` (`ASPNETCORE_ENVIRONMENT=Development`) turns on: applying migrations at startup, the test users, the OpenAPI document and Swagger UI, and the mock payment `simulate` endpoint.

## Errors

Every error is [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457): 400 invalid input or a payment notification with an invalid signature, 401 missing, invalid or expired token or wrong credentials, 403 action on another user's booking, 404 unknown room, booking, payment provider or payment (or another user's booking requested by id), 409 overlap, already cancelled, already started, a status change not allowed in the current status (for example cancelling an expired booking), changed by a concurrent request or email already registered, 503 exchange-rate or payment provider unavailable, 500 unexpected error (no internal details). Without a token, an unknown route also returns 401 rather than 404, so anonymous callers cannot probe which routes exist. Validation errors list problems per field:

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

Integration tests in `tests/MeetingRoomBooking.Api.IntegrationTests` call the real API (`WebApplicationFactory<Program>`) backed by PostgreSQL in Testcontainers. The API's `TimeProvider` is replaced with a test clock fixed at `2026-12-01T00:00Z`, so the hard-coded dates in the tests stay in the future whatever the real date is. Tests authenticate as the seeded users through the real login endpoint; token lifetime is checked against the same test clock. The background expiry worker is set to a one-day interval so it never runs during a test; expiry tests run the same sweep directly. `IExchangeRateProvider` is replaced with a fake whose rates and availability each test sets, so the tests never call Frankfurter. Payments use the real mock provider; tests sign notifications with it and post them to the notification endpoint like a provider would.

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
| `CreateBooking_ForeignCurrency_StoresOriginalAmountRateAndEurAmount` | USD 30 at 0.85 and UAH 1250 at 0.020424 are stored with the price, original amount, currency, rate, rate date and EUR amount (25.50 and 25.53), and `amount × rate` rounds to the stored EUR amount. |
| `CreateBooking_Eur_UsesRateOneWithoutCallingProvider` | An EUR amount is stored with rate 1 and the provider is not called. |
| `CreateBooking_AmountBelowPrice_Returns400` | An amount that converts to less than the price returns 400 (`amount`). |
| `CreateBooking_CurrencyUnknownToProvider_Returns400` | A well-formed currency the provider does not know returns 400 (`currency`). |
| `CreateBooking_MalformedCurrency_Returns400WithoutCallingProvider` | `usd`, `EURO` and `U1D` return 400 (`currency`) without a provider call. |
| `CreateBooking_AmountWithMoreThanTwoDecimals_Returns400` | An amount with 3 decimals returns 400 (`amount`). |
| `CreateBooking_PaidRoomWithoutAmount_OrFreeRoomWithAmount_Returns400` | A paid room without an amount and a free room with one both return 400 (`amount`). |
| `CreateBooking_ProviderUnavailable_Returns503AndCreatesNoBooking` | When the provider fails, the API returns 503 ProblemDetails and creates no booking. |
| `CreateBooking_PaidRoom_StartsPendingMockPaymentWithCheckoutUrl` | A paid booking starts a `Pending` mock payment with a reference and checkout URL; the payment stores the original amount, currency and EUR amount. |
| `SimulatePayment_Success_ConfirmsBooking` | A successful payment confirms the booking and completes the payment. |
| `SimulatePayment_Failure_MarksBookingPaymentFailedAndFreesTheSlot` | A failed payment marks the booking `PaymentFailed`, and another user can book the slot. |
| `SimulatePayment_OtherUsersPayment_Returns404` | Bob cannot simulate Alice's payment; her booking stays pending. |
| `Notification_RepeatedSuccessAndLaterFailure_Return200AndChangeNothing` | A repeated success and a later failure both return 200 and change nothing; all three notifications are recorded, one applied. |
| `Notification_InvalidOrMissingSignature_Returns400WithoutSideEffects` | A tampered or unsigned notification returns 400 ProblemDetails; the booking and payment stay pending and nothing is recorded. |
| `Notification_SuccessAfterPaymentDeadline_DoesNotConfirmAndRequiresRefund` | A success after the deadline, before or after the sweep, leaves the booking `Expired` and the payment `RefundRequired`. |
| `Notification_SuccessForDifferentAmount_FailsBookingAndRequiresRefund` | A success for another amount fails the booking and marks the payment for refund. |
| `Notification_UnknownProviderOrPayment_Returns404` | An unknown provider or payment reference returns 404. |

### Run the tests

```bash
dotnet test
```

Docker must be running; no database setup is needed. One PostgreSQL container serves the whole run, and before each test the payments, bookings and registered (non-seeded) users are deleted and the clock is reset, so the tests are independent.

The client has unit tests for UTC date handling, booking price and amount/currency checks, and error messages (including 503): `cd client && npm test -- --watch=false`.

## Assumptions and known limitations

Assumptions:

- All times are UTC; a schedule date is a UTC day. Request times without an offset are rejected rather than guessed.
- Room prices are in EUR per hour, and the price of a booking is the hourly price × its duration.
- For a paid room the user enters the amount they pay, in any currency; it is converted to EUR and must cover the price. A larger amount is accepted as is.
- Rooms and schedules are public to every logged-in user; booking details beyond the schedule, and changes, are for the owner or an admin only. Users who register get the `User` role; admins exist only as seeded accounts.
- Only `Confirmed` is a confirmed reservation; a `PendingPayment` booking still holds its slot until it is paid, fails or expires.

Known limitations:

- **Authentication:** no refresh tokens (log in again after expiry), no server-side logout or token revocation, no password reset, no external identity providers. Test users and their passwords exist only in `Development`.
- **Expiry:** between sweeps, `GET` may still show an overdue booking as `PendingPayment` for up to `Bookings:ExpirySweepInterval`; it no longer blocks new bookings of the slot.
- **Exchange rates:** not cached, so every non-EUR booking calls Frankfurter; the rate is the provider's latest published one (on weekends and holidays it may be a few days old, see `exchangeRateDate`); a booking rejected after the rate call (for example a concurrent overlap) has still used one provider call.
- **Payments:** only the mock provider exists, with a placeholder checkout URL. Refunds are not performed: a payment in `RefundRequired` (late, mismatched or for a cancelled booking) has to be refunded by hand. A failed or expired booking cannot be paid again; the user creates a new one. The booking is saved before the payment is started, so if saving the payment itself fails, the booking stays pending until it expires. The notification endpoint answers with an empty 200; real providers may expect a provider-specific acknowledgement.
- **Client:** the token lives in `sessionStorage`, so a script injected into the page (XSS) could read it; an HttpOnly cookie would avoid that but needs cookie auth and CSRF protection in the API. Logout only forgets the token in the browser; the token stays valid until it expires. Cancel is offered only for your own bookings, also for admins (no admin screens). The mock payment buttons are shown in every build, but the API answers them with 404 outside `Development`; there is no real checkout page. The schedule lists only slot-holding bookings, so `PaymentFailed` and `Expired` bookings are visible only in the message right after the action.
- **Lists:** `GET /api/bookings/mine` and the room schedule have no paging.

## AI usage

The project was implemented with Claude Code. Every prompt used is listed in chronological order: Day 1 in [PROMPTS.md](PROMPTS.md), Day 2 in [PROMPTS2.md](PROMPTS2.md).
