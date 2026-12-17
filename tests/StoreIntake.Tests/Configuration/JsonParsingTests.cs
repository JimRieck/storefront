using StoreIntake.Core.Configuration;
using StoreIntake.Core.Messages;

namespace StoreIntake.Tests.Configuration;

public class JsonParsingTests
{
    private readonly CapacityConfig _config = TestData.CapacityConfig;

    [Fact]
    public void Capacity_config_loads_stores_with_time_zones_and_carriers()
    {
        var store101 = _config.FindStore("101")!;
        var store245 = _config.FindStore("245")!;

        Assert.Equal("America/Detroit", store101.TimeZone);
        Assert.Equal(["PARCEL", "LASTMILE"], store101.Carriers);
        Assert.Equal("America/Chicago", store245.TimeZone);
        Assert.Null(_config.FindStore("999"));
    }

    [Fact]
    public void Base_schedules_are_keyed_by_day_of_week()
    {
        var schedules = _config.FindStore("245")!.BaseSchedules;
        var fromNov30 = schedules.Single(s => s.EffectiveFrom == new DateOnly(2026, 11, 30));

        Assert.Equal(2, schedules.Count);
        Assert.Equal(new CapacityLimits(4, 10), fromNov30.Days[DayOfWeek.Monday]);
        Assert.Equal(CapacityLimits.Zero, fromNov30.Days[DayOfWeek.Sunday]);
    }

    [Fact]
    public void Overrides_and_shut_offs_load_with_dates()
    {
        var store245 = _config.FindStore("245")!;

        Assert.Equal(new DateOverride(new DateOnly(2026, 11, 24), 20, 60, "Promo surge"), store245.Overrides.Single());
        Assert.Equal(new ShutOff(new DateOnly(2026, 11, 24), "Ice storm"), store245.ShutOffs.Single());
    }

    [Fact]
    public void Carriers_load_pickup_windows_buffers_and_blackouts()
    {
        var parcel = _config.FindCarrier("PARCEL")!;

        Assert.Equal(new TimeOnly(12, 0), parcel.PickupWindow.Start);
        Assert.Equal(new TimeOnly(15, 0), parcel.PickupWindow.End);
        Assert.Equal(60, parcel.FulfillmentBufferMinutes);
        Assert.Equal(30, parcel.StagingBufferMinutes);
        Assert.Equal([new DateOnly(2026, 11, 26)], parcel.BlackoutDates);
    }

    [Fact]
    public void Order_messages_load_in_arrival_order_including_duplicates()
    {
        var ids = TestData.OrderMessages.Select(m => m.MessageId).ToList();

        Assert.Equal(16, ids.Count);
        Assert.Equal(2, ids.Count(id => id == "m-001"));        // m-001 is delivered twice
        Assert.True(ids.IndexOf("m-003") < ids.IndexOf("m-004")); // the v2 update arrives before the v1 create
        Assert.Equal(MessageTypes.OrderUpdated, TestData.Message("m-003").Type);
    }

    [Fact]
    public void Order_message_fields_parse_to_typed_values()
    {
        var m001 = TestData.Message("m-001");

        Assert.Equal(new DateTimeOffset(2026, 11, 22, 14, 0, 0, TimeSpan.Zero), m001.SentAt);
        Assert.Equal(new DateOnly(2026, 11, 23), m001.Payload.ShipDate);
        Assert.Equal(4, m001.Payload.TotalItems);
    }
}
