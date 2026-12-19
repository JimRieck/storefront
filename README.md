# StoreFront: Store Order Intake Service

This service makes a store's final accept or reject decision for orders routed to it by an upstream Order Management System (OMS). It reads OMS messages concurrently and processes them idempotently. It checks each order against the store's capacity and carrier rules, using the message's `sentAt` as "now", then persists the order and decision and keeps the committed load for each store and ship date. Each decision is published as an `OrderAccepted` or `OrderRejected` event. A read API reports the resolved capacity, committed load, remaining capacity and carrier deadlines for any store and date.

The brief is in [Assessment-Instructions.md](Assessment-Instructions.md). Design notes are in [DESIGN.md](DESIGN.md). AI instructions and artifacts are in [AGENTS.md](AGENTS.md) and [docs/ai/](docs/ai/).

A Blazor web UI (MudBlazor) shows capacity and decisions, and .NET Aspire starts the API and the UI together for local development.

![Capacity page](docs/screenshots/capacity.png)

## Prerequisites

- .NET 10 SDK. [global.json](global.json) pins `10.0.400` with `rollForward: latestFeature`, so a newer SDK on the machine (for example .NET 11) won't be picked up by accident.
- A trusted HTTPS development certificate, for Aspire and the web UI. Run this once if you haven't already:

  ```powershell
  dotnet dev-certs https --trust
  ```

## Run everything with Aspire (recommended)

```powershell
dotnet run --project src/StoreFront.AppHost
```

The AppHost starts the API, waits for its `/health` check, then starts the web UI with the API's address injected through service discovery. The console prints the Aspire dashboard link (for example `https://localhost:17179/login?t=...`). The dashboard shows both resources, their logs, traces and metrics, and their endpoints.

| Resource | URL |
|---|---|
| Web UI | https://localhost:7161 (http://localhost:5041 redirects to https) |
| API | http://localhost:5068 and https://localhost:7029 |

Aspire is for local orchestration only. The API runs fine on its own, as shown next, and the web UI can run without Aspire if you set `StoreFrontApi:BaseUrl` to the API's address.

## Run the API on its own

```powershell
dotnet run --project src/StoreFront.Api
```

At startup the service:

1. Loads `data/capacity-config.json`.
2. Replays `data/order-messages.json` once through the concurrent intake consumer and logs one line per message, then a summary: `Intake finished: Accepted=6, Duplicate=1, Stale=1, Rejected=8`.
3. Appends every published decision event, one JSON line each, to `out/decisions.jsonl` under the app's output folder. With `dotnet run` that is `src/StoreFront.Api/bin/Debug/net10.0/out/decisions.jsonl`. The file is truncated at each start.
4. Serves the read API on the URL from `launchSettings.json` (http://localhost:5068).

Settings live in the `Intake` section of [appsettings.json](src/StoreFront.Api/appsettings.json). Relative paths resolve against the app's output folder.

| Setting | Default | Purpose |
|---|---|---|
| `MessagesPath` | `data/order-messages.json` | OMS messages to replay at startup |
| `ConfigPath` | `data/capacity-config.json` | Stores, schedules, overrides, shut-offs, carriers |
| `OutputPath` | `out/decisions.jsonl` | Decision event output |
| `WorkerCount` | `4` | Number of concurrent intake workers |

### Read API

| Endpoint | Returns |
|---|---|
| `GET /stores/{storeId}/capacity/{date}` | Resolved capacity, committed and remaining load, and carrier deadlines for one store and date (`yyyy-MM-dd`) |
| `GET /stores` | Each configured store with its time zone and assigned carriers |
| `GET /decisions?storeId=` | Every published decision in decision-time order; `storeId` is optional. Reasons use the published codes, for example `NO_ORDER_CAPACITY` |
| `GET /health` | `Healthy` (200) once the startup replay has finished, `Unhealthy` (503) while it is still running or if it failed. Aspire waits on this before starting the web UI. `GET /alive` is liveness only and is healthy as soon as the process is up |

The response records are in `src/StoreFront.Contracts`, shared with the web UI.

`GET /stores/{storeId}/capacity/{date}`

```powershell
curl http://localhost:5068/stores/101/capacity/2026-11-23
```

```json
{"storeId":"101","date":"2026-11-23","timeZone":"America/Detroit",
 "capacity":{"maxOrders":3,"maxItems":12,"source":"Base","reason":null},
 "committed":{"orders":3,"items":10},"remaining":{"orders":0,"items":2},
 "carriers":[
  {"carrierCode":"PARCEL","blackedOut":false,"cutoffLocal":"2026-11-23T11:00:00-05:00","cutoffUtc":"2026-11-23T16:00:00+00:00","stagingDeadlineLocal":"2026-11-23T11:30:00-05:00","stagingDeadlineUtc":"2026-11-23T16:30:00+00:00"},
  {"carrierCode":"LASTMILE","blackedOut":false,"cutoffLocal":"2026-11-23T14:00:00-05:00","cutoffUtc":"2026-11-23T19:00:00+00:00","stagingDeadlineLocal":"2026-11-23T15:30:00-05:00","stagingDeadlineUtc":"2026-11-23T20:30:00+00:00"}]}
```

- `source` is `Base`, `Override`, `ShutOff` or `NoSchedule`.
- `remaining` is never below 0.
- Only carriers assigned to the store are listed.
- An unknown store returns 404 and a malformed date returns 400, both as ProblemDetails.

[StoreFront.Api.http](src/StoreFront.Api/StoreFront.Api.http) has ready-made requests: a base day, the Black Friday override, the ice-storm shut-off, the PARCEL blackout, an unknown store and an invalid date.

## Web UI

`src/StoreFront.Web` is a Blazor Web App (Interactive Server) built with MudBlazor 9.16.0. It is read-only and calls the API through a typed `HttpClient`. Dates are shown as MM/dd/yyyy.

- **Capacity** (`/`): pick a store and a ship date (default 11/23/2026). It shows the capacity source (Base, Override, ShutOff or NoSchedule) and any reason, committed orders and items against the maximum, what remains, each carrier's cutoff and staging deadline in local time and UTC, and the next 7 days. Deep links work, for example `/?store=245&date=2026-11-24` for the ice-storm shut-off.
- **Decisions** (`/decisions`): every published decision with its outcome, reason codes and details, filterable by store.
- If the API can't be reached, both pages show an error banner instead of failing.

| Shut-off day | Decisions |
|---|---|
| ![Store 245 shut off on 11/24/2026](docs/screenshots/capacity-shutoff.png) | ![Decisions page](docs/screenshots/decisions.png) |

## Run the tests

```powershell
dotnet test
```

There are 88 tests (xUnit with FluentAssertions 7.x). They all pass with zero build warnings. The tests start the API in memory with `WebApplicationFactory`; they don't start Aspire or the web UI.

| Suite | Tests | Covers |
|---|---|---|
| `CapacityResolverTests` | 12 | Effective-dated base schedule, override, shut-off precedence, no schedule; config loader validation |
| `CarrierRulesTests` | 20 | Cutoff and staging in local time and UTC, DST change (10/30 vs 11/02), Chicago time, exact-cutoff boundary, blackout, assignment |
| `DecisionEngineTests` | 18 | Every reason code, all failing reasons listed together, exact-fit capacity, invalid messages |
| `OrderIntakeProcessorTests` | 14 | Duplicates, out-of-order versions, updates that resize, move or no longer fit; 40 concurrent orders for 3 slots; 25 parallel copies of one message; concurrent date moves without deadlock |
| `IntakeReplayTests` | 4 | Full replay of `order-messages.json`: every outcome, the final ledger, published events, 5 deterministic runs |
| `CapacityEndpointTests` | 9 | Read API through `WebApplicationFactory`: base, override, shut-off, blackout, DST offset, 404 and 400 |
| `StoreAndDecisionEndpointTests` | 4 | `GET /stores`; `GET /decisions` count, order, reason codes and the store filter |
| `IntakeReadinessHealthCheckTests` | 3 | Readiness is unhealthy while the replay runs or after it fails, healthy once it finishes |
| `JsonlDecisionWriterTests`, `IntakeHostTests`, `HealthEndpointTests` | 4 | JSONL format, startup replay in the real host, `/health` returns `Healthy` after the replay, `/alive` |

## Project layout

```
src/StoreFront.Domain          Pure, deterministic rules. No I/O and no clock.
  Configuration/                 Records that mirror capacity-config.json
  Capacity/                      CapacityResolver (shut-off > override > base schedule)
  Carriers/                      CarrierRules: assignment, blackout, cutoff and staging (IANA time zones)
  Orders/                        OrderValidator, DecisionEngine, ReasonCode
  Messages/                      OrderMessage envelope as OMS sends it
  Intake/                        OrderIntakeProcessor (idempotency, versions, locking) and its interfaces
  Events/                        OrderAccepted / OrderRejected and IDecisionPublisher
src/StoreFront.Infrastructure  Config loader, in-memory store/ledger/dedupe/locks, message source, bus, JSONL writer
src/StoreFront.Api             ASP.NET Core host: read API plus the BackgroundService consumer (partitioned dispatcher)
src/StoreFront.Contracts       API response records shared by the API and the web UI (no dependencies)
src/StoreFront.Web             Blazor Web App (Interactive Server, MudBlazor): Capacity and Decisions pages
src/StoreFront.AppHost         .NET Aspire AppHost: starts the API, then the web UI
src/StoreFront.ServiceDefaults Aspire service defaults: health checks, OpenTelemetry, service discovery, resilience
tests/StoreFront.Tests         xUnit + FluentAssertions
data/                          Provided input files
docs/screenshots/              Web UI screenshots
```

## Persistence choice

Orders, the capacity ledger and processed message ids are kept in memory behind `IOrderStore`, `ICapacityLedger` and `IProcessedMessages`. I chose in-memory for the time box and because it keeps the replay deterministic and the tests fast with no external setup.

The processor holds a per-order lock, then per-`(storeId, shipDate)` locks taken in sorted order, while it reads, decides, releases the old reservation, reserves the new one and saves. Two concurrent messages can't both take the last slot.

What this does and doesn't guarantee:

- **Atomic within one process only.** The locks are in-process and the state is in memory, so this holds for a single instance, and nothing survives a restart.
- **Publishing happens after the state change.** A crash between the two could lose an event; in production an outbox closes that gap.
- **Deterministic per store and ship date.** Messages for the same `(storeId, shipDate)` are processed in arrival order, so their results don't depend on timing. The replay of the supplied file gives the same outcomes every run because no order in it moves between dates.
- **Updates that move dates.** An update that moves an order to another date touches two partitions. The counts stay correct, but its result relative to messages on the other date can depend on timing.

Running more than one instance needs the database transaction and Service Bus sessions described in [DESIGN.md](DESIGN.md): the order row, the capacity row and the processed-message key written in one Azure SQL transaction, with a transactional outbox for events.

## Outcome of every message

These are from an actual replay (`dotnet run`; also asserted by `IntakeReplayTests`), in arrival order.

| # | Message | Order | Store | Carrier | Ship date | Outcome | Reasons | Why |
|---|---|---|---|---|---|---|---|---|
| 1 | m-001 | O-1001 v1 | 101 | PARCEL | 11/23/2026 | Accepted | | 1/3 orders, 4/12 items |
| 2 | m-001 | O-1001 v1 | 101 | PARCEL | 11/23/2026 | Duplicate | | same messageId redelivered; no change, no event |
| 3 | m-003 | O-1003 v2 | 101 | PARCEL | 11/23/2026 | Accepted | | update arrived before create; treated as create (5 items) |
| 4 | m-004 | O-1003 v1 | 101 | PARCEL | 11/23/2026 | Stale | | v1 is older than stored v2; ignored, no event |
| 5 | m-005 | O-1004 v1 | 101 | PARCEL | 11/23/2026 | Accepted | | takes the last order slot (3/3, 10/12 items) |
| 6 | m-006 | O-1005 v1 | 101 | PARCEL | 11/23/2026 | Rejected | NO_ORDER_CAPACITY | orders 3/3 committed |
| 7 | m-007 | O-1006 v1 | 101 | PARCEL | 11/24/2026 | Rejected | PAST_CUTOFF | sent 11:30 EST, cutoff 11:00 |
| 8 | m-008 | O-2001 v1 | 245 | PARCEL | 11/24/2026 | Rejected | STORE_SHUT_OFF | ice storm shut-off beats the promo override |
| 9 | m-009 | O-2002 v1 | 245 | PARCEL | 11/25/2026 | Accepted | | sent 10:30 CST, cutoff 11:00 CST (17:00Z) |
| 10 | m-010 | O-1007 v1 | 101 | PARCEL | 11/26/2026 | Rejected | CARRIER_UNAVAILABLE | PARCEL blacked out on Thanksgiving |
| 11 | m-011 | O-0901 v1 | 101 | PARCEL | 10/30/2026 | Rejected | PAST_CUTOFF | still EDT: sent 11:30 EDT, cutoff 11:00 (15:00Z) |
| 12 | m-012 | O-0902 v1 | 101 | PARCEL | 11/02/2026 | Accepted | | after DST ends: sent 10:30 EST, cutoff 11:00 (16:00Z) |
| 13 | m-013 | O-2003 v1 | 245 | PARCEL | 11/30/2026 | Rejected | NO_ITEM_CAPACITY | new schedule from 11/30: 12 items > 10 |
| 14 | m-014 | O-1008 v1 | 101 | PARCEL | 11/27/2026 | Accepted | | Black Friday override 5/20 allows 15 items |
| 15 | m-015 | O-9999 v1 | 999 | PARCEL | 11/23/2026 | Rejected | INVALID_MESSAGE | unknown store 999 and qty 0 |
| 16 | m-016 | O-1009 v1 | 101 | LASTMILE | 11/23/2026 | Rejected | NO_ORDER_CAPACITY, NO_ITEM_CAPACITY | orders 3/3; items 10 + 4 > 12 (before the 14:00 cutoff) |

Fourteen decision events were published (6 `OrderAccepted`, 8 `OrderRejected`). None were published for the duplicate or the stale message.

Final committed load (every other store/date is 0):

| Store | Ship date | Orders | Items | Capacity |
|---|---|---|---|---|
| 101 | 11/23/2026 | 3 | 10 | 3 / 12 (Base, Monday) |
| 101 | 11/02/2026 | 1 | 1 | 3 / 12 (Base, Monday) |
| 101 | 11/27/2026 | 1 | 15 | 5 / 20 (Override, Black Friday) |
| 245 | 11/25/2026 | 1 | 1 | 10 / 40 (Base, Wednesday) |

## Time spent

Started 11:06 AM ET on 12/19/2026 (the first commit is 11:07 AM). Finished 3:00 PM ET on 12/19/2026. This is a fresh, time-boxed second attempt in a new repository; an earlier, untimed attempt was set aside and its code was not reused. Commit timestamps show the history.
