using StoreIntake.Core.Decisions;
using StoreIntake.Host.Publishing;

namespace StoreIntake.Tests.Publishing;

public class ReasonCodeNamesTests
{
    [Fact]
    public void Every_reason_code_has_a_distinct_wire_code()
    {
        var wireCodes = Enum.GetValues<ReasonCode>().Select(code => code.ToWireCode());

        wireCodes.Should().OnlyHaveUniqueItems().And.HaveCount(Enum.GetValues<ReasonCode>().Length);
    }

    [Theory]
    [InlineData(ReasonCode.NoOrderCapacity, "NO_ORDER_CAPACITY")]
    [InlineData(ReasonCode.StoreShutOff, "STORE_SHUT_OFF")]
    [InlineData(ReasonCode.InvalidOrder, "INVALID_ORDER")]
    public void Reason_codes_map_to_the_codes_oms_expects(ReasonCode code, string expected)
    {
        code.ToWireCode().Should().Be(expected);
    }
}
