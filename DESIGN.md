# Design notes

## Assumptions and questions for the product owner

| Topic | Decision taken | Question |
|---|---|---|
| Partial acceptance | None: accept or reject the whole order. | May a store accept some lines and reject the rest? |
| Update before create | Upsert; the highest `version` wins whatever the type. An update for an unseen order is a create; older versions are `Stale`, with no event. | Does `version` always increase per order? |
| Accepted order updated so it no longer fits | Reject it and release the old slot. | Keep the earlier version instead? |
| "Late" | `sentAt` after the cutoff (pickup start minus buffer) in store local time. Exactly at the cutoff is on time; the staging deadline is informational. | Should clock skew matter, or staging reject? |
| Shut-off | `STORE_SHUT_OFF` plus any carrier and cutoff failures, without the implied capacity codes. | Does OMS want the capacity codes too? |
| Invalid messages | `INVALID_MESSAGE` (not in the brief) with details: unknown store, qty ≤ 0, bad envelope. | Dead-letter only, with no `OrderRejected`? |
| Unknown carrier | `CARRIER_UNAVAILABLE`, not invalid. | Right signal for OMS to re-route? |
| No effective schedule | Zero capacity (`NoSchedule`). | Config error to alert on? |
| Cancellations | Not handled; rejected as an unknown type. | In scope? Should they release capacity? |
| Dedupe retention | Message ids kept for the process lifetime. | How long can OMS redeliver? |
| Updates that move dates | Allowed: release the old date, check the new one. | Is there a cutoff after which an order can't move? |
| Display dates | People see MM/dd/yyyy; JSON, keys and routes stay ISO 8601. | Confirm OMS sends ISO dates. |

## Key decisions and trade-offs

- **Pure Domain, `sentAt` as the clock.** No I/O or system clock, so results are reproducible. IANA time zones handle the 10/30 vs 11/02 DST change.
- **Every failing reason is listed**, each with a detail.
- **Idempotency.** Duplicates by `messageId`, ordering by `version` per order. Rejected versions are stored, so lower versions arriving later are stale.
- **Locking.** The processor locks the order, then its `(storeId, shipDate)` keys in sorted order (two keys when an order moves dates), so there's no deadlock and read-decide-release-reserve is atomic. A test races 40 orders for 3 slots: always exactly 3 accepted.
- **Partitioned workers.** Messages go to one of N workers by an FNV-1a hash of `storeId|shipDate`, keeping arrival order per key while keys run in parallel, like Service Bus sessions. Correctness comes from the locks; FNV just keeps logs comparable across runs.
- **What the concurrency model guarantees.** Results are deterministic per store and ship date, given arrival order within that partition. An update that moves dates touches two partitions, so its result relative to the other date's messages depends on timing: counts stay correct, but ordering may differ between runs (the replay file has none). Atomicity relies on in-process locks over in-memory state: single instance, no durability. Scale-out needs the SQL transaction and sessions below.
- **Publish after persist.** A crash in between could lose an event; production uses an outbox.
- **In-memory persistence** behind interfaces, for the time box. **One host** runs the API and consumer; in Azure they scale separately.
- **Readiness.** `/health` is unhealthy until the startup replay finishes; `/alive` is liveness only.
- **Aspire is local only.** It starts the API, then the UI, with service discovery and a dashboard; in Azure the projects map to Container Apps or Functions via `azd`.
- **Read-only Blazor Interactive Server UI.** It calls the API with shared `Contracts` records, never Domain, and loads on page open or filter change (no polling).
- **Skipped:** cancellations, the outbox, authentication, OpenAPI, live UI updates, and eviction of lock and dedupe entries.

## Azure target architecture

```
OMS ─▶ Service Bus queue (sessions = storeId|shipDate, duplicate detection)
        ─▶ Functions, session trigger ─▶ Azure SQL: orders, capacity_ledger,
                                          processed_messages, outbox
        outbox relay ─▶ Service Bus topic "order-decisions" ─▶ OMS
Read API (Function app or Container Apps) ─▶ Azure SQL
```

- **Messaging: Service Bus queue with sessions and duplicate detection.** Ordered processing per store/date, parallel across keys, with per-message dead-lettering. *Rejected: Event Hubs*: partition-level ordering, no per-message settlement.
- **Compute: Azure Functions (isolated worker) with a session trigger; the read API there or on Container Apps.** Scales with queue depth; the processor moves over unchanged. *Rejected: AKS*, too much overhead at this scale.
- **Data: Azure SQL.** One transaction writes the order, the ledger row (`UPDLOCK` or `rowversion`) and the processed-message key, so a reserve or release is atomic across instances, even across two dates. *Rejected: Cosmos DB*, where a date move crosses partitions and loses the transactional batch.
- **Publishing: transactional outbox** in the same transaction, relayed to the `order-decisions` topic. No event is lost or published unpersisted. *Rejected: publishing after commit*, which can lose events.
- **Observability and config:** Application Insights correlated by `messageId` and `orderId`, with rejects-by-reason metrics. Capacity config in SQL or App Configuration, so shut-offs need no deploy.
