# SHIP-142: Remote-area surcharge + cent differences on large orders

**Reported by:** Customer Support / Finance
**Priority:** Medium

## 1. Remote-area surcharge (new)
Orders shipping to Canada's northern territories cost us more to deliver.
Add a remote-area surcharge for postal codes starting with **X** (NT, NU) or **Y** (YT).
Finance says "about 15% of shipping, but never less than $10".

## 2. Cent differences (bug)
Finance reconciles shipping charges against the carrier invoice. On some large orders
our charge is **1 cent different** from what Finance calculates by hand.
Example from Finance: order with many lines, GOLD customer, express.
They round once at the end; they think we round "somewhere in the middle".

## Notes
- Calculator: `src/Shipping.Core/ShippingCostCalculator.cs` (legacy, no tests).
- Don't change behaviour for anything not mentioned in this ticket.
