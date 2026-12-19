# Design notes

## Assumptions and questions for the product owner

| Topic | Decision taken | Question to ask |
|---|---|---|
| Partial acceptance | None. An order is accepted whole or rejected whole. | May a store accept some lines or quantities and reject the rest? |
| Update before create | Upsert: the highest `version` wins whatever the message type, and an update for an unseen order is treated as a create. Older versions become `Stale`, with no event. | Is `version` guaranteed to increase monotonically per order? |
| Accepted order updated so it no longer fits | Reject the new version and release the old reservation. | Should the store keep the previously accepted version instead? |
| What "late" means | Late means `sentAt` is after the cutoff (pickup start minus fulfillment buffer) in store local time. Exactly at the cutoff is on time. The staging deadline is informational only. | Should arrival time or clock skew between OMS and the store matter? Should the staging deadline ever reject? |
| Shut-off | Reports `STORE_SHUT_OFF` plus any carrier and cutoff failures, but not the implied capacity codes. | Does OMS want `NO_ORDER_CAPACITY` and `NO_ITEM_CAPACITY` listed as well? |
| Invalid messages | Rejected with `INVALID_MESSAGE`, a code not in the brief, with details: unknown store, qty 0 or less, bad envelope. | Should invalid messages go only to a dead-letter queue rather than producing an `OrderRejected`? |
| Unknown carrier | Treated as `CARRIER_UNAVAILABLE`, not invalid. | Is that the right signal for OMS to re-route? |
| No effective schedule | Zero capacity (source `NoSchedule`). | Is a missing schedule a config error to alert on? |
| Cancellations | Not handled. `OrderCancelled` is an unknown type and is rejected as invalid. | Is cancellation in scope, and should it release capacity? |
| Dedupe retention | Processed message ids are kept for the process lifetime. | How long can OMS redeliver? That sets the retention window. |
| Updates that move dates | Allowed. The old date's slot is released and the new date is checked. | Is there a cutoff after which an order may no longer move? |
| Display dates | People see MM/dd/yyyy. Machine formats (JSON, keys, routes) stay ISO 8601. | Confirm OMS sends ISO dates. |

## Key design decisions and trade-offs

- **The Domain is pure, with `sentAt` as the clock.** Capacity resolution, carrier rules and the decision engine have no I/O and never read the system clock, so every result can be reproduced and unit-tested. Store local time uses `TimeZoneInfo` with IANA ids, which makes the DST change (10/30 vs 11/02) correct.
- **Every failing dimension is listed.** The engine checks shut-off, carrier, cutoff, order capacity and item capacity without stopping at the first failure, and returns the codes in a fixed order with a human-readable detail for each.
- **Idempotency.** Duplicates are detected by `messageId`. Ordering is by `version` per order. A rejected version is also stored, so a lower version arriving later is stale.
- **Locking.** For each message the processor locks the order, then the affected `(storeId, shipDate)` keys in sorted order. One key is involved normally, two when an order moves dates. Because the lock order is fixed, there's no deadlock, and reading the load, deciding, releasing and reserving happen atomically. A test runs 40 concurrent orders for 3 slots and always gets exactly 3 accepted.
- **Partitioned workers.** The consumer routes each message to one of N workers by a hash of `storeId|shipDate`. Arrival order is kept per store/date, so the replay is deterministic, while different keys run in parallel. This is the in-process equivalent of Service Bus sessions. FNV-1a is used instead of `string.GetHashCode()`. Strictly, only consistency within one process is needed, and the built-in hash would do. FNV simply keeps the worker assignment the same from run to run, which makes logs easier to compare. Correctness comes from the locks, not the partitioning.
- **Publish after persist.** The decision is saved, then the event is published. In memory that gap can't lose data. In production a crash between the two could lose an event, so an outbox closes that gap (see below).
- **In-memory persistence** behind interfaces, for the time box and for deterministic tests.
- **One host** runs both the read API and the `BackgroundService` consumer. That's simple to run and test. In Azure they would scale separately.
- **Aspire for local development only.** The AppHost starts the API and the web UI, wires the UI to the API through service discovery, and gives a dashboard with logs, traces and metrics. It isn't a production dependency: in Azure the same projects map to Container Apps or Functions, deployed with `azd`.
- **The UI is read-only Blazor Interactive Server.** It calls the API over HTTP using shared `Contracts` records and never references Domain, so it can't bypass the API's rules. It reads data when a page loads or a filter changes; it doesn't poll or push live updates, which was enough for this data set.
- **Skipped for the time box:** cancellations, the outbox, authentication, OpenAPI, live UI updates, and eviction of lock and dedupe entries.

## Azure target architecture

```
OMS ──▶ Service Bus queue "order-intake" (sessions: storeId|shipDate, duplicate detection)
          │
          ▼
     Azure Functions (isolated worker, session trigger) ──▶ Azure SQL
          │                                                  orders, capacity_ledger,
          │                                                  processed_messages, outbox
          ▼
     Outbox relay ──▶ Service Bus topic "order-decisions" ──▶ OMS subscription
     Read API (same Function app or Container Apps) ──▶ Azure SQL
```

- **Messaging: a Service Bus queue with sessions (`SessionId = storeId|shipDate`) and duplicate detection.** Sessions give ordered, single-consumer processing per store/date with parallelism across keys, the same model as the in-process partitions, and dead-lettering and settlement are per message. *Rejected: Event Hubs*, which orders only at the partition level and has no per-message dead-letter or settlement.
- **Compute: Azure Functions (isolated worker) with a Service Bus session trigger, with the read API on the same Function app or on Container Apps.** It scales with queue depth and session count without servers to manage, and the processor code moves over unchanged. *Rejected: AKS*, which is too much operational overhead for this scale.
- **Data store: Azure SQL.** One transaction writes the order row, the capacity ledger row (with `UPDLOCK` or a `rowversion` check) and the processed-message unique key, so a reserve or release is atomic even across two dates when an order moves. *Rejected: Cosmos DB*, because an order moving dates crosses partitions and loses the transactional batch.
- **Decision publishing: a transactional outbox table** written in the same SQL transaction and relayed to a Service Bus topic `order-decisions` that OMS subscribes to. No decision is published without being persisted, and none is lost on a crash. *Rejected: publishing directly after commit*, which can lose an event if the process dies between the commit and the send.
- **Observability and config:** Application Insights with `messageId` and `orderId` as correlation ids and a metric for rejects by reason code. Capacity config in SQL tables or Azure App Configuration, so stores can change shut-offs and overrides without a deploy.
