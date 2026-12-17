# Design notes

## Assumptions and questions for the product owner

Where the brief leaves a choice open, I made a decision so the service could ship. Each one has a question to confirm with the product owner.

| Topic | Decision taken | Question for the product owner |
|---|---|---|
| Partial acceptance | All or nothing per order. An order ships as one unit, and OMS can re-route all of it. | Should a store ever accept some lines and reject the rest? |
| Update for an unseen order | Every message carries the full order, so the highest version is applied as if it were a create (m-003). | Will updates always carry the full order, or could OMS send deltas? |
| Stale or reordered versions | A version that is not greater than the stored one is ignored and publishes nothing. | Is version strictly increasing per order? |
| Update to an accepted order | Release the old load, check the new payload, and reject it if it no longer fits. The order is then rejected, so OMS can re-route it. | Would OMS rather the store keep the original acceptance and reject only the change? |
| What "late" means | Late means `sentAt` is strictly after the cutoff. A message sent exactly at the cutoff is on time. Processing time is ignored, as the brief asks. | Should arrival time ever count? |
| Shut-off codes | `STORE_SHUT_OFF` alone. Zero capacity is a result of the shut-off, not a separate failing check. | Does OMS also want `NO_ORDER_CAPACITY` and `NO_ITEM_CAPACITY` on a shut-off day? |
| Invalid messages | An unknown store or type, no items, or a quantity of zero or less produces `OrderRejected` with a new code, `INVALID_ORDER`. | Is a new code acceptable, or should invalid messages only go to a dead-letter queue? |
| Duplicates | Dedupe on `messageId`, kept for good. A duplicate publishes nothing new. | Is `messageId` unique across OMS, and how long must we remember it? |
| Who gets the last slot | First come, first served, in arrival order per store. | Should an earlier `sentAt` ever win a slot back? |
| Config changes | Config is read once at startup. Accepted orders are not re-checked if capacity drops later. | If a store is shut off after it accepted orders, who un-accepts them? |
| Cancellations | Not in the data, so out of scope. An `OrderCancelled` that releases load would be one new branch in the processor. | Will OMS send cancellations? |

The m-003 decision changes another result. If an update for an unseen order were rejected instead, m-016 would fail on orders only and not on items.

## Design decisions and trade-offs

**A pure core with an imperative shell.** `StoreIntake.Core` has no I/O, no clock and no framework dependencies. The message's `sentAt` is passed in as "now". Capacity resolution, carrier windows and the decision are plain functions over records. Persistence, messaging and HTTP live in `StoreIntake.Host`, behind two small ports (`IIntakeStore` and `IIntakeQueries`). This is lightweight tactical DDD: value objects and domain language, without aggregates or repositories that this size doesn't need.

**One class per rule.** Each rejection reason is an `IDecisionRule` that returns zero or more codes. The engine runs every rule and collects all the codes, so "return every failing dimension" falls out of the design. Adding a rule means one class and one test.

**Time zones on the store's wall clock.** Cutoff and staging deadline are computed in the store's IANA zone: subtract the buffer from the pickup start on the local clock, then apply the offset in effect at that local time. This is what makes m-009 (Chicago) and m-011/m-012 (either side of the DST change) come out right.

**Version ordering and full-state updates.** Order state is keyed by `orderId`, and the highest version wins. Created and Updated go through the same path: release the order's current load, run the rules against the new payload, and commit the new load if it is accepted.

**One transaction per message, plus an outbox.** These are written together in one SQLite transaction:

- the processed `messageId`;
- the order record;
- the committed load;
- an outbox row.

A crash therefore never counts load twice or loses a decision. A relay publishes from the outbox after the commit and then marks the rows published. Delivery is at least once, with `eventId` (the `messageId`) as the consumer's dedupe key. The in-memory store implements the same port and passes the same tests.

**Concurrency by partitioning, not locks.** Messages are routed to workers by a stable FNV-1a hash of `storeId`. One store is processed in order by one worker while other stores run in parallel. Committed load for a store is only ever written by its own worker. A test replays the whole file twice across 8 workers and gets the same load as a sequential run. SQLite allows one writer at a time, so writes also pass through a lock. That lock would go away on Azure SQL.

**Aspire for local orchestration only.** The AppHost runs the one service with the Aspire dashboard. The trimmed service defaults add OpenTelemetry and health checks. Besides the standard ASP.NET Core and runtime metrics, the service emits a span per message and a `storeintake.decisions` counter by outcome and reason code. That is the same telemetry the Azure design sends to Application Insights. The service does not depend on Aspire to run: `dotnet run` on the host and the tests work without it. I kept the AppHost to the one project, because the data needs no container (SQLite is embedded and the publisher writes a file).

**What I left out on purpose.**

- The Service Bus emulator: it needs Docker plus SQL Edge and adds no rule coverage. The partitioner already models sessions.
- Database migrations: `EnsureCreated` is enough for a demo.
- The optional Blazor page.
- MediatR, AutoMapper and extra projects.

## Azure target architecture

The local design maps onto Azure one to one:

- the `storeId` partitioner becomes Service Bus sessions;
- SQLite becomes Azure SQL;
- the outbox and relay stay as they are;
- the JSONL publisher becomes a Service Bus topic.

| Concern | Choice | Why it fits | Rejected alternative |
|---|---|---|---|
| Inbound messages | Service Bus queue with sessions (`SessionId = storeId`), duplicate detection and a dead-letter queue | Ordered, exclusive processing per store while stores scale out, which removes the capacity race | Event Hubs: ordered partitions but no per-message settle or dead-lettering, and more than this volume needs |
| Data store | Azure SQL Database | Order, load, dedupe record and outbox row commit in one ACID transaction, and the capacity counter needs strong consistency | Cosmos DB: transactional batches only work within one partition, and the outbox, counters and cross-store reporting are simpler in SQL |
| Compute | Container Apps running this same ASP.NET Core image for the API and the consumer, scaled by KEDA on queue depth | Same host model as local, scales to zero, no cluster to run | Azure Functions: a good fit, but it splits one app across two hosting models and gives less control over session concurrency |
| Publishing | Outbox relayed to a Service Bus topic `order-decisions`, with a subscription for OMS | A decision is published if and only if it was committed, and other teams can subscribe later | Publishing straight after commit: a crash between the commit and the send loses the event, and OMS never re-routes the order |
| Capacity config | Azure SQL (or Blob for a first version), cached with a short TTL | Store managers change capacity during the day | Baked into the image: a weather shut-off would need a deploy |
| Observability | OpenTelemetry to Application Insights, with metrics for decisions by reason code, queue lag and DLQ depth | Rejections by code is the first thing operations will ask for | Logs only: nothing alerts on a dead-letter spike |
