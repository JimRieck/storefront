# Notes on AI use

## Where it helped

- **Tracing the sample data before writing code.** The assistant hand-traced all 16 messages against the config and explained the trap behind each one: DST on November 1, Chicago against Detroit time, an update arriving before its create, shut-off against override, a base schedule starting on the exact date, and capacity shared across carriers. That table became `GoldenReplayTests`. When the code was written, it matched the table on the first run. I then broke one expectation on purpose to confirm the test really checks the codes.
- **Scaffolding and plumbing.** Project layout, EF Core SQLite mapping, the outbox relay, the bounded-channel partitioner and the `WebApplicationFactory` setup went quickly, so the time went into rules and tests.
- **Turning design talk into docs.** The assumptions table and the Azure comparison started as roadmap notes and needed only light editing for these docs.

## Where it was wrong, and how it was caught

| What the AI did | Why it was wrong | How it was caught |
|---|---|---|
| Wrote `onResult?.Invoke(process(message))` in the partitioner worker | With a null callback, C# skips the whole call, `process(message)` included, so no message was processed at all | A new partitioner test saw 0 results. A small repro confirmed it. Fixed by calling `process` first, with a comment explaining why. |
| Compared two `OrderRecord` instances with record equality in a test | Records with list properties compare the lists by reference, so equal-looking records were not equal | The test failed. It now compares the identity fields. |
| `dotnet add package` chose EF Core 11.0.1 | EF Core 11 targets .NET 11 only, and the project is .NET 10 | The build failed. Pinned to 10.0.16. |
| Put all records in one file, put JSON helpers in Core under vague names (`Json.cs`, `JsonDefaults`), used `///` comments, wrapped parameters across lines, and indexed into test results with `[1]` | Readable enough, but against the conventions I wanted | Code review. Each fix went into `AGENTS.md` so it didn't come back. |
| Used string literals for the OMS wire codes and a do/while for the relay loop | Magic strings, and a loop that reads less plainly than it could | PR review comments. The codes moved to `WireReasonCodes`. The loop became one publish at startup, then `while (await timer.WaitForNextTickAsync(...))`. |

## How the output was checked

- **An independent oracle.** The outcome table was traced from the data files before any rule code existed, and `GoldenReplayTests` asserts every row, both final loads and the event count.
- **Tests for each high-risk area.** Time zones and DST, precedence, dedupe and versions, concurrency (a double replay across 8 workers), all reason codes on one order, and the API contract.
- **The same tests on both stores.** `IntakeProcessorTests<TStore>` runs against the in-memory and SQLite stores, so a persistence bug can't hide behind the fake.
- **Smoke runs of the real host.** 14 lines in `decisions.jsonl`, and a `curl` of the capacity endpoint checked against the table.
- **Human review of every diff** before it was committed.

## Watch list for future AI changes

These mistakes are easy to make in this domain and would break a sample message:

- comparing UTC `sentAt` to a local cutoff without converting (m-009);
- using a fixed UTC offset instead of the IANA zone (m-011, m-012);
- stopping at the first failed rule (m-016);
- picking the wrong base schedule (m-013);
- ordering by `sentAt` instead of version (m-003, m-004).
