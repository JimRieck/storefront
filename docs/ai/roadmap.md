# Roadmap (as executed)

The plan was made from the brief and the data before any code was written. Each step is one reviewable commit. The estimates are from the original plan, which fit the 3 to 4 hour time box with a buffer.

| Step | Scope | Estimate | Commit(s) | Committed (ET, 12/19/2026) |
|---|---|---|---|---|
| 0 | Brief and data; solution, projects, Directory.Build.props, .editorconfig, AGENTS.md, health test | 10m | `81531e3`, `a99a239` | 11:07 AM, 11:08 AM |
| 1 | Config model, loader, capacity resolution (base, override, shut-off) | 25m | `3282796` | 11:13 AM |
| 2 | Carrier assignment, blackout, cutoff and staging (IANA time zones, DST) | 25m | `f9fc083` | 11:15 AM |
| (review) | One type per file, no XML docs, FluentAssertions | | `fbe0e34` | 11:24 AM |
| 3 | Order validation and the decision engine (all reason codes) | 30m | `15c4c84` | 11:30 AM |
| 4 | Idempotent intake processor, order store, capacity ledger, keyed locks | 35m | `53e2a8e` | 11:38 AM |
| (review) | MM/dd/yyyy display dates | | `118d449` | 11:38 AM |
| 5 | Partitioned concurrent consumer, decision events, JSONL publisher, hosted worker | 25m | `ee0b0da` | 11:56 AM |
| (review) | Descriptive names, single-line parameter lists | | `1132a24` | 11:56 AM |
| 6 | Read API `GET /stores/{storeId}/capacity/{date}` | 20m | `aa0baac` | 12:02 PM |
| 7 | README, DESIGN, AI artifacts | 30m | `d3f6bb2` | 12:21 PM |
| | Buffer | 30 to 40m | | |
| 8 | Aspire AppHost and ServiceDefaults (extra scope, added by me) | not planned | `1cc8d66` | 12:21 PM |
| 9 | Contracts project, `GET /stores` and `GET /decisions`, Blazor UI with MudBlazor (extra scope, added by me) | not planned | `724888f` | 12:51 PM |
| 10 | Docs updated for Aspire and the UI | not planned | (this commit) | |

Steps 0 to 7 were the planned scope, about 3h20m with the buffer. Steps 8 and 9 weren't in the original plan; I added them after the core service was done, to make local development and review easier.

## Expected outcomes, worked out from the data before coding

The traps found in the data were these:

- m-001 is delivered twice.
- O-1003's v2 update arrives before its v1 create.
- Store 101 has 3 order slots on 11/23.
- 10/30 falls before the DST change and 11/02 after it.
- Store 245 is in Chicago time.
- Store 245 has both a shut-off and an override on 11/24.
- PARCEL is blacked out on 11/26.
- Store 245's schedule changes on 11/30.
- 11/27 has a Black Friday override.
- m-015 has an unknown store and a qty of 0.
- m-016 uses LASTMILE on the already-full 11/23.

| Message | Expected |
|---|---|
| m-001 | Accepted; second copy Duplicate |
| m-003 / m-004 | v2 Accepted, then v1 Stale |
| m-005 | Accepted (last slot) |
| m-006 | NO_ORDER_CAPACITY |
| m-007 | PAST_CUTOFF |
| m-008 | STORE_SHUT_OFF |
| m-009 | Accepted (Chicago cutoff 17:00Z) |
| m-010 | CARRIER_UNAVAILABLE |
| m-011 | PAST_CUTOFF (EDT cutoff 15:00Z) |
| m-012 | Accepted (EST cutoff 16:00Z) |
| m-013 | NO_ITEM_CAPACITY |
| m-014 | Accepted (override 5/20) |
| m-015 | INVALID_MESSAGE |
| m-016 | NO_ORDER_CAPACITY, NO_ITEM_CAPACITY |

This table became `IntakeReplayTests`, and the real replay matched it exactly (see the README).

## Planned assumptions

- No partial acceptance.
- Upsert, with the highest version winning.
- An update that no longer fits is rejected and its old slot released.
- Exactly at the cutoff is on time.
- The staging deadline is informational.
- A shut-off suppresses the capacity codes.
- Invalid messages get `INVALID_MESSAGE`.

These are explained with product-owner questions in [DESIGN.md](../../DESIGN.md).
