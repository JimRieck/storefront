# AGENTS.md

Context for AI coding assistants (Claude, GitHub Copilot, and others) working in this repository.
Copy to `.github/copilot-instructions.md` if your tool expects that path.

## What this is

A store's **order intake service**. It reads order messages from the upstream Order Management System (OMS),
makes the final accept or reject decision against store capacity and carrier rules, persists the result,
and publishes `OrderAccepted` or `OrderRejected`. A read API exposes resolved capacity per store and date.

## Layout

- `src/StoreIntake.Core` - pure domain. Records, capacity resolution, carrier windows, decision rules.
  **No I/O, no clock, no framework dependencies.** Everything here is deterministic and unit tested.
- `src/StoreIntake.Host` - ASP.NET Core host: read API, background consumer, persistence, publisher, telemetry.
- `src/StoreIntake.ServiceDefaults` - OpenTelemetry and health checks shared by the host (the Aspire service defaults, trimmed).
- `src/StoreIntake.AppHost` - Aspire AppHost for local orchestration and the dashboard. It only starts the host; no rules live here.
- `tests/StoreIntake.Tests` - xUnit tests for Core rules, the processor, a golden replay of `data/`, and the API.
- `data/` - the provided `capacity-config.json` and `order-messages.json`. Never edit these.

## Rules of the domain (do not "simplify" these)

- Capacity is per store, per ship date, shared by all carriers. Two limits: `maxOrders` and `maxItems` (sum of quantities).
- Resolution precedence: **shut-off > date override > base schedule**. Base schedule = latest `effectiveFrom` on or before the date.
- Cutoff = pickup window start - `fulfillmentBufferMinutes`; staging deadline = start - `stagingBufferMinutes`,
  both in the **store's local time zone** on the ship date. Use IANA ids with `TimeZoneInfo`, never fixed offsets.
- "Now" is the message's `sentAt`. Never use `DateTime.Now`, `DateTime.UtcNow` or `TimeProvider.System` in Core.
- Run **every** check and return **every** failing reason code. Do not short-circuit.
- Message ordering is by `version` per order, not by `sentAt` or arrival order.

## Conventions

- .NET 10, C# latest, nullable enabled, warnings are errors.
- No `///` XML doc comments: name types and parameters so they explain themselves. Use a `//` comment only to explain a non-obvious why.
- Keep parameter lists, method calls and expression bodies on one line; do not wrap arguments or parameters onto separate lines.
- One type per file, named after the type. Prefer `record` / `readonly record struct` for data and value objects; file-scoped namespaces.
- Use domain language from the spec in names: `ShipDate`, `CommittedLoad`, `Cutoff`, `StagingDeadline`, `ReasonCode`.
- Each decision rule is one small class implementing the rule interface. Adding a rule = one class + one test.
- Tests use FluentAssertions 7.x (`x.Should().Be(...)`), pinned below 8 because 8+ is commercially licensed.
- Every behavior change comes with a test. Prefer tests that use the real messages in `data/` when one exists.
- Keep it small. Do not add MediatR, AutoMapper, generic repositories or projects beyond the five that exist.

## Commands

```bash
dotnet build
dotnet test
dotnet run --project src/StoreIntake.Host
```
