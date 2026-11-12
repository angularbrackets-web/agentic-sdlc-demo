using Shipping.Core;
using Xunit;

namespace Shipping.Core.Tests;

// The only test that existed before SHIP-142: it just checks an empty order.
public class SmokeTests
{
    [Fact]
    public void EmptyOrder_CostsNothing()
    {
        Assert.Equal(0, new ShippingCostCalculator().Calculate(new Order()));
    }
}
