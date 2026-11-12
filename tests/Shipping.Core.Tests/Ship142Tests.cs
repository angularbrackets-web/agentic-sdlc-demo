using Shipping.Core;
using Xunit;
using static Shipping.Core.Tests.CharacterizationTests;

namespace Shipping.Core.Tests;

// SHIP-142 acceptance criteria (see runs/SHIP-142/01_spec.md).
public class Ship142Tests
{
    private static readonly ShippingCostCalculator Calc = new();

    // AC5: Finance-style GOLD + express orders with many lines now match exact maths, rounded once half-up.
    [Fact]
    public void AC5_GoldExpress_ManyLines_DoubleNoiseRemoved() =>
        Assert.Equal(139.76, Calc.Calculate(new Order { Express = true, CustomerTier = "GOLD", Lines = Repeat(17, 3, 2) }));

    [Fact]
    public void AC5_GoldExpress_ManyLines_MidpointRoundsUp() =>
        Assert.Equal(194.21, Calc.Calculate(new Order { Express = true, CustomerTier = "GOLD", Lines = Repeat(15, 5, 1.96) }));

    // AC6: exact half cents round up (AwayFromZero), not to even.
    [Theory]
    [InlineData(5.1, 15.89)]  // exact 15.885
    [InlineData(15.1, 20.39)] // exact 20.385
    public void AC6_HalfCent_RoundsUp(double kg, double expected) =>
        Assert.Equal(expected, Calc.Calculate(new Order { Lines = { Line(1, kg) } }));
}
