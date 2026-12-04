using System;
using System.Collections.Generic;

namespace Shipping.Core
{
    // NOTE: legacy code, written ~2014, "do not touch unless you have to".
    // Calculates the shipping charge for an order.
    public class ShippingCostCalculator
    {
        public double Calculate(Order order)
        {
            if (order == null) throw new ArgumentNullException("order");
            if (order.Lines == null || order.Lines.Count == 0) return 0;

            // SHIP-142: money is exact decimal, rounded once at the end (half-up).
            // Weight stays double so weight-band selection is unchanged.
            decimal total = 0;
            double weight = 0;
            int count = 0;

            foreach (var l in order.Lines)
            {
                double w = l.WeightKg * l.Quantity;
                weight = weight + w;
                count = count + l.Quantity;

                // per-line handling charge
                decimal h = 0;
                if (l.IsFragile) h = 2.35m * l.Quantity;
                else h = 0.85m * l.Quantity;
                if (l.IsOversize) h = h + 7.5m;
                total = total + h;
            }

            // base rate by weight band (convert weight before subtracting, to avoid double noise)
            if (weight <= 1) total = total + 6.99m;
            else if (weight <= 5) total = total + 9.99m;
            else if (weight <= 20) total = total + 14.99m + ((decimal)weight - 5m) * 0.45m;
            else total = total + 21.74m + ((decimal)weight - 20m) * 0.38m;

            // express
            if (order.Express)
            {
                total = total * 1.65m;
            }

            // loyalty discount (gold customers)
            if (order.CustomerTier == "GOLD")
            {
                if (count > 50) total = total - total * 0.12m;
                else total = total - total * 0.05m;
            }

            // free shipping promo for big orders (not for express)
            if (!order.Express && order.SubtotalAmount >= 500 && weight <= 30)
            {
                return 0;
            }

            // SHIP-142: remote-area surcharge (NT, NU, YT), 15% of the charge, at least $10
            if (IsRemote(order.PostalCode))
            {
                total = total + Math.Max(total * 0.15m, 10m);
            }

            return (double)Math.Round(total, 2, MidpointRounding.AwayFromZero);
        }

        // Postal codes starting with X (NT, NU) or Y (YT), any case, ignoring surrounding spaces.
        private static bool IsRemote(string postalCode)
        {
            if (string.IsNullOrWhiteSpace(postalCode)) return false;
            char first = char.ToUpperInvariant(postalCode.Trim()[0]);
            return first == 'X' || first == 'Y';
        }
    }

    public class Order
    {
        public List<OrderLine> Lines { get; set; } = new List<OrderLine>();
        public bool Express { get; set; }
        public string CustomerTier { get; set; } = "STANDARD";
        public double SubtotalAmount { get; set; }
        public string PostalCode { get; set; } = "";
    }

    public class OrderLine
    {
        public string Sku { get; set; } = "";
        public int Quantity { get; set; }
        public double WeightKg { get; set; }
        public bool IsFragile { get; set; }
        public bool IsOversize { get; set; }
    }
}
