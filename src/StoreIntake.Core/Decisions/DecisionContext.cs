using StoreIntake.Core.Capacity;
using StoreIntake.Core.Carriers;
using StoreIntake.Core.Configuration;
using StoreIntake.Core.Messages;

namespace StoreIntake.Core.Decisions;

// LoadBefore excludes this order's own load, so an update is judged against everyone else's orders.
public sealed record DecisionContext(StoreConfig Store, CarrierConfig? Carrier, CarrierWindow? Window, OrderPayload Order, DateTimeOffset SentAt, ResolvedCapacity Capacity, CommittedLoad LoadBefore);
