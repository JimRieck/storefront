# Notes on using AI

## Where it helped

- **Reading the data for traps before coding.** It worked out the expected outcome of every message up front: the 10/30 vs 11/02 DST change, Chicago time for store 245, the update arriving before its create, shut-off beating the same-day override, the effective-dated schedule change on 11/30, and the Black Friday override. That table became the replay test.
- **Scaffolding.** The solution, the projects, shared build settings, the analyzers and AGENTS.md.
- **Tests.** It turned each rule and each sample message into test cases, including the concurrency tests: 40 orders racing for 3 slots, 25 parallel copies of one message, and orders moving between dates concurrently.

## Where it was wrong or needed correcting

- It committed before I had reviewed the code. I changed the workflow to "make the changes, I review, then commit and push".
- It wrote `///` XML docs and put several types in one file. I removed the docs and split the files.
- It used xUnit `Assert`. When I asked for FluentAssertions, it flagged that v8 has a commercial license and pinned 7.x.
- Its bad-date test example, "11/23/2026", caused confusion about which ship date format was wanted. After a clarifying question we settled on MM/dd/yyyy for display only and changed the example to "2026-13-45".
- It used unclear variable names (`b`, `d`, `hash`). I had them renamed and added a naming rule.
- When explaining the partitioner, it said the hash had to be stable across processes. Only consistency within one process is needed for correctness. The FNV hash stayed, but DESIGN.md now says this honestly.
- Early on it pushed a feature branch before we agreed to work on `main`. I had to move the commits.
- The machine's default SDK was .NET 11. It caught this and pinned .NET 10 with `global.json`.

- It caused the ship date picker's clipping. It put an inline `max-width: 240px` on the `MudDatePicker`, and MudBlazor copies a picker's `Style` onto the calendar popover as well, so the calendar was squeezed and the Fri and Sat columns were cut off. I caught it from a screenshot. The fix moved the width onto a wrapper element.
- Aspire 17 made `AddProject<T>` obsolete, and with warnings treated as errors the AppHost wouldn't build. It switched to `AddDotnetProject(name, path)`.
- The Aspire service defaults map their own `/health`, which clashed with the custom health endpoint. The custom endpoint was removed, and `/health` now returns `Healthy`.

## How the output was verified

- The expected outcomes were worked out by hand from the data and encoded in `IntakeReplayTests`, which replays the real file five times and checks every outcome, the final ledger and the published events.
- Dedicated DST and time-zone tests check exact UTC offsets, not just instants.
- The concurrency tests were rerun many times (13 or more runs) to check they are stable.
- I ran the app, read the log summary and `decisions.jsonl`, and called the read API with curl.
- I ran the whole system under Aspire and checked the UI against the data: store 101 on 11/23/2026 shows 3 / 3 orders and 10 / 12 items, store 245 on 11/24/2026 shows the ice-storm shut-off, and the Decisions page lists 14 decisions. The screenshots in `docs/screenshots` are from that run.
- I reviewed every step before it was committed (88 tests, zero warnings).
