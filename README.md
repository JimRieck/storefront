# Store Order Intake Service

A store's order intake service. It reads order messages from the upstream Order Management System (OMS),
decides accept or reject against the store's capacity and carrier rules, stores the decision and the
committed load, and publishes `OrderAccepted` or `OrderRejected`. A read API returns the resolved capacity
for a store and date.

- Design notes: [docs/design-notes.md](docs/design-notes.md)
- AI usage: [docs/ai/prompts.md](docs/ai/prompts.md) and [docs/ai/notes.md](docs/ai/notes.md)
- Guidance for AI assistants working in this repo: [AGENTS.md](AGENTS.md)

## Prerequisites

- .NET 10 SDK (`global.json` pins 10.0.100 and rolls forward to the latest feature band)

No Docker, database server or message broker is needed. SQLite is embedded.

## Run

```bash
dotnet run --project src/StoreIntake.Host
```

On startup the host:

1. loads `data/capacity-config.json`;
2. replays `data/order-messages.json` through the store-partitioned consumer;
3. writes orders, committed load, processed message ids and the outbox to `out/storeintake.db`;
4. publishes each committed decision from the outbox to `out/decisions.jsonl`, one JSON line per event.

`out/` is created under the working directory. Delete it to start from an empty database. If you run the host
again without deleting it, every message is a duplicate, so nothing new is decided or published.

Then query the read API (the port comes from `launchSettings.json`):

```bash
curl http://localhost:5203/stores/101/capacity/2026-11-23
```

```json
{
  "storeId": "101",
  "date": "2026-11-23",
  "timeZone": "America/Detroit",
  "source": "Base",
  "sourceReason": null,
  "capacity": { "orders": 3, "items": 12 },
  "committed": { "orders": 3, "items": 10 },
  "remaining": { "orders": 0, "items": 2 },
  "carriers": [
    { "carrierCode": "PARCEL", "cutoffLocal": "2026-11-23T11:00:00-05:00", "cutoffUtc": "2026-11-23T16:00:00Z", "stagingDeadlineLocal": "2026-11-23T11:30:00-05:00", "stagingDeadlineUtc": "2026-11-23T16:30:00Z" },
    { "carrierCode": "LASTMILE", "cutoffLocal": "2026-11-23T14:00:00-05:00", "cutoffUtc": "2026-11-23T19:00:00Z", "stagingDeadlineLocal": "2026-11-23T15:30:00-05:00", "stagingDeadlineUtc": "2026-11-23T20:30:00Z" }
  ]
}
```

`/health` reports readiness and `/alive` liveness.

Other dates worth trying: `/stores/101/capacity/2026-11-27` (Black Friday override),
`/stores/245/capacity/2026-11-24` (shut-off beats an override on the same date) and
`/stores/245/capacity/2026-11-30` (new base schedule takes effect). An unknown store returns 404 and a
malformed date returns 400.

A published decision looks like this:

```json
{"eventId":"m-007","eventType":"OrderRejected","orderId":"O-1006","version":1,"storeId":"101","carrier":"PARCEL","shipDate":"2026-11-24","reasonCodes":["PAST_CUTOFF"],"decidedAt":"2026-11-24T16:30:00+00:00"}
```

### Run with Aspire

```bash
dotnet run --project src/StoreIntake.AppHost
```

The AppHost starts the service and opens the Aspire dashboard (the login link is printed in the console). The dashboard shows:

- the service's console logs and health;
- structured logs;
- a `ProcessOrderMessage` trace span for each message, tagged with message, order, store, outcome and reason codes;
- the `storeintake.decisions` metric, broken down by outcome and reason codes;
- ASP.NET Core and runtime metrics.

The service's links are on the dashboard's Resources page. The default launch profile uses HTTPS, so on a new machine run `dotnet dev-certs https --trust` once first. Under Aspire the working directory is `src/StoreIntake.Host`, so `out/` is created there.

### Settings

Everything under `Intake` in `src/StoreIntake.Host/appsettings.json` can be overridden the usual ASP.NET Core
ways, for example `dotnet run --project src/StoreIntake.Host -- --Intake:Partitions=8` or the environment variable `Intake__Partitions=8`.

| Setting | Default | Meaning |
|---|---|---|
| `CapacityConfigPath` | `data/capacity-config.json` | Capacity config, relative to the app folder |
| `MessagesPath` | `data/order-messages.json` | Messages to replay, relative to the app folder |
| `DecisionsPath` | `out/decisions.jsonl` | Where decisions are published |
| `ConnectionString` | `Data Source=out/storeintake.db` | SQLite database |
| `Partitions` | `4` | Number of store-partitioned workers |
| `PartitionCapacity` | `1024` | Bounded queue size per partition |
| `OutboxPollMilliseconds` | `500` | How often the relay checks the outbox |
| `OutboxBatchSize` | `100` | Events published per relay pass |

## Test

```bash
dotnet test
```

The suite runs in a few seconds and covers:

- capacity precedence;
- carrier windows across time zones and the November 1 DST change;
- every decision rule, and that all failing codes are returned;
- dedupe and version ordering;
- the in-memory and SQLite stores (the same tests run against both);
- the outbox relay;
- the partitioned consumer;
- the read API and health endpoints through `WebApplicationFactory`;
- a golden replay of the whole sample file.

## Outcome of every sample message

`GoldenReplayTests` replays `data/order-messages.json` in arrival order and asserts every row of this table,
so the table and the code cannot drift apart. Store 101 is in Detroit (Eastern), store 245 in Chicago (Central).
PARCEL's cutoff is 11:00 local and LASTMILE's is 14:00 local.

| Message | Order | Store, carrier, ship date | Outcome | Reason codes | What it tests |
|---|---|---|---|---|---|
| m-001 | O-1001 | 101, PARCEL, Mon Nov 23 | Accepted | | Baseline: 1 order, 4 items of 3 / 12 |
| m-001 | O-1001 | same | Duplicate (ignored) | | Exact redelivery: load stays at 1 order |
| m-003 | O-1003 v2 | 101, PARCEL, Nov 23 | Accepted | | Update arrives before its create; applied as full state |
| m-004 | O-1003 v1 | 101, PARCEL, Nov 23 | Stale (ignored) | | Older version after a newer one; version decides, not `sentAt` |
| m-005 | O-1004 | 101, PARCEL, Nov 23 | Accepted | | Takes the last order slot: 3 orders, 10 items |
| m-006 | O-1005 | 101, PARCEL, Nov 23 | Rejected | `NO_ORDER_CAPACITY` | Order limit reached while items still fit |
| m-007 | O-1006 | 101, PARCEL, Tue Nov 24 | Rejected | `PAST_CUTOFF` | Sent 11:30 EST, cutoff 11:00 |
| m-008 | O-2001 | 245, PARCEL, Tue Nov 24 | Rejected | `STORE_SHUT_OFF` | Shut-off and override on the same date; shut-off wins |
| m-009 | O-2002 | 245, PARCEL, Wed Nov 25 | Accepted | | 16:30Z is 10:30 CST, before cutoff (Detroit time would wrongly reject it) |
| m-010 | O-1007 | 101, PARCEL, Thu Nov 26 | Rejected | `CARRIER_UNAVAILABLE` | PARCEL blackout on Thanksgiving |
| m-011 | O-0901 | 101, PARCEL, Fri Oct 30 | Rejected | `PAST_CUTOFF` | Still EDT (UTC-4): 15:30Z is 11:30 local |
| m-012 | O-0902 | 101, PARCEL, Mon Nov 2 | Accepted | | After DST ends (UTC-5): the same 15:30Z is 10:30 local |
| m-013 | O-2003 | 245, PARCEL, Mon Nov 30 | Rejected | `NO_ITEM_CAPACITY` | New base schedule effective exactly Nov 30 (4 / 10) |
| m-014 | O-1008 | 101, PARCEL, Fri Nov 27 | Accepted | | Black Friday override 5 / 20 (base 3 / 12 would reject 15 items) |
| m-015 | O-9999 | 999, PARCEL, Nov 23 | Invalid | `INVALID_ORDER` | Unknown store and a zero quantity |
| m-016 | O-1009 | 101, LASTMILE, Nov 23 | Rejected | `NO_ORDER_CAPACITY`, `NO_ITEM_CAPACITY` | Capacity is shared across carriers; both codes are returned |

Totals: 6 accepted, 7 rejected, 1 invalid, 2 ignored, so 14 decision events are published.
Committed load at the end: store 101 has 3 orders / 10 items on Nov 23, 1 / 1 on Nov 2 and 1 / 15 on Nov 27;
store 245 has 1 / 1 on Nov 25.

## Layout

```
src/StoreIntake.Core    Pure domain: config and message records, capacity resolution, carrier windows,
                        decision rules, the intake processor and its storage ports. No I/O, no clock.
src/StoreIntake.Host    ASP.NET Core host: read API, partitioned consumer, SQLite store with outbox,
                        outbox relay and decision publisher, JSON source generation, telemetry.
src/StoreIntake.ServiceDefaults  OpenTelemetry and health checks (the Aspire service defaults, trimmed).
src/StoreIntake.AppHost Aspire AppHost: runs the service locally with the dashboard.
tests/StoreIntake.Tests xUnit + FluentAssertions 7 (pinned below 8, which needs a commercial license).
data/                   The provided sample files, unchanged.
```
