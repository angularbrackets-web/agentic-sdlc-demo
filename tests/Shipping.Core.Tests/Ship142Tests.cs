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

    // AC2: remote (X/Y, any case, trimmed) adds 15% of the charge after express + GOLD.
    // Express 100 kg: 87.4335 x 1.15 = 100.548525 -> 100.55 (non-remote: 87.43).
    [Theory]
    [InlineData("X0A 0H0")]
    [InlineData("Y1A 2B3")]
    [InlineData("y1a")]
    [InlineData("x0e")]
    [InlineData("  X0E  ")]
    public void AC2_Remote_Adds15Percent(string postalCode) =>
        Assert.Equal(100.55, Calc.Calculate(new Order { Express = true, PostalCode = postalCode, Lines = { Line(1, 100) } }));

    // Rule order: 15% is taken after the GOLD discount. 87.4335 x 0.95 = 83.061825; x 1.15 = 95.52109875.
    [Fact]
    public void AC2_Remote_SurchargeOnChargeAfterExpressAndGold() =>
        Assert.Equal(95.52, Calc.Calculate(new Order { Express = true, CustomerTier = "GOLD", PostalCode = "X0A", Lines = { Line(1, 100) } }));

    // AC3: when 15% < $10, exactly $10 is added.
    [Fact]
    public void AC3_Remote_MinimumTenDollars() =>
        Assert.Equal(17.84, Calc.Calculate(new Order { PostalCode = "Y1A", Lines = { Line(1, 0.5) } }));

    [Fact]
    public void AC3_Remote_MinimumTenDollars_Gold() => // 58.4672 + 10
        Assert.Equal(68.47, Calc.Calculate(new Order { CustomerTier = "GOLD", PostalCode = "X", Lines = { Line(60, 0.1) } }));

    // Floor boundary: just below and just above 15% = $10. (Whether the floor is compared on the
    // rounded or unrounded charge can't be observed here: near the boundary both give the same cents.
    // AC2 covers "no rounding before the surcharge" for the 15% branch.)
    [Theory]
    [InlineData(135.99, 76.67)] // charge 66.6662, 15% = 9.99993 < 10 -> +10 = 76.6662
    [InlineData(136.20, 76.76)] // charge 66.746, 15% = 10.0119 > 10 -> 76.7579 (the floor would give 76.75)
    public void AC3_Remote_FloorBoundary(double kg, double expected) =>
        Assert.Equal(expected, Calc.Calculate(new Order { PostalCode = "X", Lines = { Line(1, kg) } }));

    // AC4: the free-shipping promo wins over the surcharge.
    [Fact]
    public void AC4_Remote_FreeShippingPromo_StaysZero() =>
        Assert.Equal(0, Calc.Calculate(new Order { SubtotalAmount = 500, PostalCode = "X0A", Lines = { Line(1, 2) } }));

    [Fact]
    public void AC4_Remote_PromoBlockedByWeight_PaysSurcharge() => // 26.77 + 10
        Assert.Equal(36.77, Calc.Calculate(new Order { SubtotalAmount = 500, PostalCode = "Y1A", Lines = { Line(1, 31) } }));

    [Fact]
    public void AC4_Remote_PromoBlockedByExpress_PaysSurcharge() => // 17.886 + 10
        Assert.Equal(27.89, Calc.Calculate(new Order { Express = true, SubtotalAmount = 500, PostalCode = "Y1A", Lines = { Line(1, 2) } }));

    // AC7: anything else is not remote.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("K1A 0B1")]
    [InlineData("AX1")]
    [InlineData("1X")]
    [InlineData("Z1A")]
    public void AC7_NotRemote_NoSurcharge(string? postalCode) =>
        Assert.Equal(7.84, Calc.Calculate(new Order { PostalCode = postalCode!, Lines = { Line(1, 0.5) } }));

    // Accepted at checkpoint 1: a non-finite weight is not a valid charge; it now throws instead of returning NaN.
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void NonFiniteWeight_Throws(double kg) =>
        Assert.Throws<System.OverflowException>(() => Calc.Calculate(new Order { Lines = { Line(1, kg) } }));
}
