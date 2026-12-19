# AGENTS.md

Instructions for AI coding agents (Claude Code, Copilot, and similar) working in this repo.

## Purpose

Store order intake service for a take-home assessment. A store receives orders from an
upstream Order Management System (OMS), makes the final accept or reject decision against
store capacity and carrier rules, persists the decision, and publishes `OrderAccepted` or
`OrderRejected` so OMS can re-route rejected orders.

The full brief is in `Assessment-Instructions.md`. Input data is in `data/`. Run/test instructions and the message outcome table are in `README.md`; design notes in `DESIGN.md`; AI artifacts in `docs/ai/`.

## Layout

| Project | Role |
|---|---|
| `src/StoreFront.Domain` | Pure, deterministic rules: capacity resolution, carrier cutoffs, validation, accept/reject decisions, plus the `OrderIntakeProcessor` and the interfaces it needs (store, ledger, dedupe, locks, publisher). No I/O, no clock, no package references. |
| `src/StoreFront.Infrastructure` | Config loader; in-memory order store, capacity ledger, processed-message set and keyed locks; JSON message source; in-memory decision bus and JSONL writer. |
| `src/StoreFront.Api` | ASP.NET Core host: read API (`/stores/{id}/capacity/{date}`, `/stores`, `/decisions`) plus the `BackgroundService` intake consumer (partitioned `IntakeDispatcher`). |
| `src/StoreFront.Contracts` | API response records shared by Api and Web. No dependencies. |
| `src/StoreFront.Web` | Blazor Web App (Interactive Server, MudBlazor), read-only. Talks to the API via `StoreFrontApiClient`; must not reference Domain or Infrastructure. Has its own `DisplayFormats`. |
| `src/StoreFront.AppHost` | .NET Aspire AppHost for local development: starts `api`, then `web` with a reference to it. Use `AddDotnetProject`, not the obsolete `AddProject<T>`. |
| `src/StoreFront.ServiceDefaults` | Aspire service defaults: health checks (`/health`, `/alive`), OpenTelemetry, service discovery, resilience. |
| `tests/StoreFront.Tests` | xUnit tests: domain rules, consumer behaviour, API via `WebApplicationFactory<Program>`. Tests do not start Aspire or the web UI. |

## Rules

- Every message's `sentAt` is "now". Never use `DateTime.Now`, `DateTime.UtcNow` or
  `DateTimeOffset.Now` in decision logic. Pass time in explicitly.
- Store local time uses `TimeZoneInfo` with IANA ids (for example `America/Detroit`).
- Capacity is serialized per `(storeId, shipDate)`: two concurrent messages must never both
  take the last slot. Different keys may proceed in parallel.
- Messages are delivered at least once, may be duplicated and may arrive out of order.
  Processing must be idempotent.
- Every rejection lists all failing reason codes, not just the first:
  `NO_ORDER_CAPACITY`, `NO_ITEM_CAPACITY`, `CARRIER_UNAVAILABLE`, `PAST_CUTOFF`, `STORE_SHUT_OFF`.
- Add or update tests with each rule you add or change.
- Small commits with conventional messages (`feat:`, `fix:`, `test:`, `chore:`, `docs:`, `refactor:`).
- Respect the 3 to 4 hour time box: prefer simple over clever. Document assumptions rather
  than building for every edge case.
- Dates shown to people (details, logs, README, UI) are MM/dd/yyyy via `DisplayFormats`. Machine formats (JSON, capacity and lock keys, API routes) stay ISO 8601 (yyyy-MM-dd).
- Tests use FluentAssertions 7.x (`x.Should().Be(...)`). Do not use xUnit `Assert`. Stay on 7.x: 8.x needs a paid commercial license.
- Descriptive names. No single-letter or vague variables (`b`, `d`, `tmp`, `hash`); single letters are fine only for loop indexes and short one-line lambdas.
- Parameter lists (methods, constructors, primary constructors, positional records) and call argument lists stay on a single line. Object/collection initializers, LINQ chains and assertion chains may wrap.
- One type per file (record, class, enum, interface), named after the type, in the folder that matches its namespace.
- Razor components keep markup only: no `@code` or `@functions` blocks. Logic, `[Inject]` services, parameters and lifecycle methods go in a `.razor.cs` code-behind partial class next to the component.
- No XML doc comments (`///`). Add a short `//` comment only where a rule is not obvious from the code.
- Build must stay at zero warnings (`TreatWarningsAsErrors` is on).

## Commands

```powershell
dotnet build
dotnet test
dotnet run --project src/StoreFront.Api
```
