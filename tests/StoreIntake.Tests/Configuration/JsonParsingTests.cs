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

        store101.TimeZone.Should().Be("America/Detroit");
        store101.Carriers.Should().Equal("PARCEL", "LASTMILE");
        store245.TimeZone.Should().Be("America/Chicago");
        _config.FindStore("999").Should().BeNull();
    }

    [Fact]
    public void Base_schedules_are_keyed_by_day_of_week()
    {
        var schedules = _config.FindStore("245")!.BaseSchedules;
        var fromNov30 = schedules.Single(s => s.EffectiveFrom == new DateOnly(2026, 11, 30));

        schedules.Should().HaveCount(2);
        fromNov30.Days[DayOfWeek.Monday].Should().Be(new CapacityLimits(4, 10));
        fromNov30.Days[DayOfWeek.Sunday].Should().Be(CapacityLimits.Zero);
    }

    [Fact]
    public void Overrides_and_shut_offs_load_with_dates()
    {
        var store245 = _config.FindStore("245")!;

        store245.Overrides.Should().ContainSingle().Which.Should().Be(new DateOverride(new DateOnly(2026, 11, 24), 20, 60, "Promo surge"));
        store245.ShutOffs.Should().ContainSingle().Which.Should().Be(new ShutOff(new DateOnly(2026, 11, 24), "Ice storm"));
    }

    [Fact]
    public void Carriers_load_pickup_windows_buffers_and_blackouts()
    {
        var parcel = _config.FindCarrier("PARCEL")!;

        parcel.PickupWindow.Should().Be(new PickupWindow(new TimeOnly(12, 0), new TimeOnly(15, 0)));
        parcel.FulfillmentBufferMinutes.Should().Be(60);
        parcel.StagingBufferMinutes.Should().Be(30);
        parcel.BlackoutDates.Should().Equal(new DateOnly(2026, 11, 26));
    }

    [Fact]
    public void Order_messages_load_in_arrival_order_including_duplicates()
    {
        var ids = TestData.OrderMessages.Select(m => m.MessageId).ToList();

        ids.Should().HaveCount(16);
        ids.Where(id => id == "m-001").Should().HaveCount(2, "m-001 is delivered twice");
        ids.IndexOf("m-003").Should().BeLessThan(ids.IndexOf("m-004"), "the v2 update arrives before the v1 create");
        TestData.Message("m-003").Type.Should().Be(MessageTypes.OrderUpdated);
    }

    [Fact]
    public void Order_message_fields_parse_to_typed_values()
    {
        var m001 = TestData.Message("m-001");

        m001.SentAt.Should().BeExactly(new DateTimeOffset(2026, 11, 22, 14, 0, 0, TimeSpan.Zero));
        m001.Payload.ShipDate.Should().Be(new DateOnly(2026, 11, 23));
        m001.Payload.TotalItems.Should().Be(4);
    }
}
