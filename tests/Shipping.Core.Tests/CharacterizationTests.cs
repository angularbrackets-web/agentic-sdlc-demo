using System;
using System.Collections.Generic;
using System.Linq;
using Shipping.Core;
using Xunit;

namespace Shipping.Core.Tests;

// Pins the legacy calculator's behaviour as of SHIP-142 (before any change).
// If one of these fails, behaviour changed: check that the ticket asked for it.
public class CharacterizationTests
{
    private static readonly ShippingCostCalculator Calc = new();

    internal static OrderLine Line(int qty, double kg, bool fragile = false, bool oversize = false) =>
        new() { Sku = "SKU", Quantity = qty, WeightKg = kg, IsFragile = fragile, IsOversize = oversize };

    internal static List<OrderLine> Repeat(int lines, int qty, double kg) =>
        Enumerable.Range(0, lines).Select(_ => Line(qty, kg)).ToList();

    [Fact]
    public void NullOrder_Throws() =>
        Assert.Throws<ArgumentNullException>(() => Calc.Calculate(null!));

    [Fact]
    public void NullLines_CostsNothing() =>
        Assert.Equal(0, Calc.Calculate(new Order { Lines = null! }));

    [Theory]
    [InlineData(0.5, 7.84)]   // band <= 1 kg
    [InlineData(1.0, 7.84)]   // band edge 1 kg
    [InlineData(5.0, 10.84)]  // band edge 5 kg
    [InlineData(20.0, 22.59)] // band edge 20 kg
    public void SingleLine_WeightBands(double kg, double expected) =>
        Assert.Equal(expected, Calc.Calculate(new Order { Lines = { Line(1, kg) } }));

    [Fact]
    public void Over20Kg_Band() =>
        Assert.Equal(27.89, Calc.Calculate(new Order { Lines = { Line(5, 5) } }));

    [Fact]
    public void Fragile_Handling() =>
        Assert.Equal(14.69, Calc.Calculate(new Order { Lines = { Line(2, 1, fragile: true) } }));

    [Fact]
    public void Oversize_Handling() =>
        Assert.Equal(25.59, Calc.Calculate(new Order { Lines = { Line(1, 10, oversize: true) } }));

    [Fact]
    public void Express_Multiplier() =>
        Assert.Equal(17.89, Calc.Calculate(new Order { Express = true, Lines = { Line(1, 2) } }));

    [Theory]
    [InlineData(10, 0.1, 14.72)]  // 5%
    [InlineData(50, 0.01, 47.02)] // 5% (50 is not > 50)
    [InlineData(51, 0.01, 44.30)] // 12%
    [InlineData(60, 0.1, 58.47)]  // 12%
    public void Gold_Discount(int qty, double kg, double expected) =>
        Assert.Equal(expected, Calc.Calculate(new Order { CustomerTier = "GOLD", Lines = { Line(qty, kg) } }));

    [Fact]
    public void Gold_LowerCase_GetsNoDiscount() =>
        Assert.Equal(15.49, Calc.Calculate(new Order { CustomerTier = "gold", Lines = { Line(10, 0.1) } }));

    [Fact]
    public void FreeShippingPromo_BigOrder() =>
        Assert.Equal(0, Calc.Calculate(new Order { SubtotalAmount = 500, Lines = { Line(1, 2) } }));

    [Fact]
    public void FreeShippingPromo_BlockedByWeight() =>
        Assert.Equal(26.77, Calc.Calculate(new Order { SubtotalAmount = 500, Lines = { Line(1, 31) } }));

    [Fact]
    public void FreeShippingPromo_BlockedByExpress() =>
        Assert.Equal(17.89, Calc.Calculate(new Order { Express = true, SubtotalAmount = 500, Lines = { Line(1, 2) } }));

    // Out of scope for SHIP-142: summed double weight is 1.0000000000000007 kg, so the order
    // falls into the 1-5 kg band ($4.36 more than exact maths). Kept as-is on purpose.
    [Fact]
    public void WeightBand_DoubleSummationQuirk_IsKept() =>
        Assert.Equal(137.93, Calc.Calculate(new Order { Express = true, CustomerTier = "GOLD", Lines = Repeat(20, 5, 0.01) }));

    // --- Today's values that SHIP-142 deliberately changes (updated in the fix commit) ---

    [Fact]
    public void ChangesInShip142_GoldExpressMidpoint() =>
        Assert.Equal(194.20, Calc.Calculate(new Order { Express = true, CustomerTier = "GOLD", Lines = Repeat(15, 5, 1.96) }));

    [Fact]
    public void ChangesInShip142_GoldExpressDoubleNoise() =>
        Assert.Equal(139.75, Calc.Calculate(new Order { Express = true, CustomerTier = "GOLD", Lines = Repeat(17, 3, 2) }));

    [Theory]
    [InlineData(5.1, 15.88)]
    [InlineData(15.1, 20.38)]
    public void ChangesInShip142_HalfCentMidpoint(double kg, double expected) =>
        Assert.Equal(expected, Calc.Calculate(new Order { Lines = { Line(1, kg) } }));

    [Fact]
    public void ChangesInShip142_RemotePostalCode_IsIgnoredToday() =>
        Assert.Equal(87.43, Calc.Calculate(new Order { Express = true, PostalCode = "X0A 0H0", Lines = { Line(1, 100) } }));
}
