# SHIP-142 — Spec (agreed with human, grill round 1)

## Evidence gathered before asking
Experiment (scratch, not committed): 200,000 random GOLD + express orders compared the current
calculator with exact `decimal` arithmetic.
- differs from exact math rounded half-up (AwayFromZero): 8 orders (e.g. 22 lines, qty 65: 252.28 vs 252.29)
- differs from exact math rounded half-to-even: 3 orders
The per-line `Math.Round(h, 2)` is effectively a no-op: 2.35*q, 0.85*q and +7.5 are always whole cents.
The real causes are (a) `double` representation error building up through `*1.65` and the GOLD discount,
and (b) `Math.Round` defaulting to banker's rounding (ToEven) on exact half-cents.

## Agreed rules
1. **Remote area**: `Order.PostalCode`, trimmed, first character `X` or `Y`, case-insensitive.
   Null, empty or whitespace = not remote.
2. **Surcharge amount** = max(15% of the charge, $10.00), where "the charge" is the shipping charge
   *after* express and the GOLD discount (unrounded). It is added last, after every existing rule.
3. **Free-shipping promo wins**: if the order qualifies for the promo (non-express, subtotal >= 500,
   weight <= 30), the result stays $0.00. No surcharge, no $10 floor.
4. **Money arithmetic in `decimal`** inside `Calculate`; no intermediate rounding; round **once** at
   the end to 2 places with `MidpointRounding.AwayFromZero` (half-up, as Finance does by hand).
5. Public API unchanged: `Calculate(Order)` still returns `double`; the model classes are unchanged.
6. The existing rule order (handling -> weight band -> express -> GOLD -> promo) is unchanged.

## Acceptance criteria
- AC1: A non-remote order is charged exactly as before, except for the 1-cent rounding corrections
  covered by AC5/AC6 (pinned by characterization tests).
- AC2: Remote postal code (X or Y, any case, leading/trailing spaces) whose 15% is >= $10 adds exactly
  15% of the charge after express+GOLD, rounded once at the end.
- AC3: Remote order whose 15% is < $10 adds exactly $10.00.
- AC4: Remote order that qualifies for the free-shipping promo is charged $0.00.
- AC5: The Finance-style case (many lines, GOLD, express) where today's code is 1 cent off now
  matches exact decimal math rounded half-up (e.g. the 252.28 -> 252.29 order).
- AC6: A charge that lands exactly on a half cent rounds up (AwayFromZero), not to even.
- AC7: Null/empty/whitespace postal codes, and codes starting with other letters (e.g. "K1A", "AX1"),
  are not remote.
- AC8: The existing empty-order and null-order behaviour is unchanged (0, ArgumentNullException).

## Out of scope
- Changing the `double` return type / `SubtotalAmount` / `WeightKg` to decimal (public API).
- Any other legacy oddity noticed (logged in the handoff, not fixed).
- Validating postal-code format beyond the first character.

## Accepted consequence
The rounding fix is in the shared calculation path, so any order (not only GOLD+express) whose exact
charge lands on a half cent, or whose `double` value carried noise, may move by 1 cent. This is the
intended fix for the bug, not a separate behaviour change.
