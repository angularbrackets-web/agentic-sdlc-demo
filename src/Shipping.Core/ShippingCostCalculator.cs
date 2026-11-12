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

            double total = 0;
            double weight = 0;
            int count = 0;

            foreach (var l in order.Lines)
            {
                double w = l.WeightKg * l.Quantity;
                weight = weight + w;
                count = count + l.Quantity;

                // per-line handling charge
                double h = 0;
                if (l.IsFragile) h = 2.35 * l.Quantity;
                else h = 0.85 * l.Quantity;
                if (l.IsOversize) h = h + 7.5;
                total = total + Math.Round(h, 2);
            }

            // base rate by weight band
            if (weight <= 1) total = total + 6.99;
            else if (weight <= 5) total = total + 9.99;
            else if (weight <= 20) total = total + 14.99 + (weight - 5) * 0.45;
            else total = total + 21.74 + (weight - 20) * 0.38;

            // express
            if (order.Express)
            {
                total = total * 1.65;
            }

            // loyalty discount (gold customers)
            if (order.CustomerTier == "GOLD")
            {
                if (count > 50) total = total - total * 0.12;
                else total = total - total * 0.05;
            }

            // free shipping promo for big orders (not for express)
            if (!order.Express && order.SubtotalAmount >= 500 && weight <= 30)
            {
                return 0;
            }

            return Math.Round(total, 2);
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
