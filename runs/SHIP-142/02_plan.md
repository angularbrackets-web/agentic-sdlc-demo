# SHIP-142 — Plan

## Root cause (bug part)
`Calculate` does all money maths in `double` and finishes with `Math.Round(total, 2)`, which uses
banker's rounding (MidpointRounding.ToEven). Two effects:
1. **Midpoint**: 15 lines x qty 5 x 1.96 kg, GOLD, express. Exact charge = 194.205 (handling 63.75 +
   base 21.74 + (147-20)*0.38 = 133.75; x1.65 = 220.6875; minus 12% = 194.205). Banker's -> **194.20**;
   Finance by hand (half-up) -> **194.21**.
2. **double noise**: 17 lines x qty 3 x 2 kg, GOLD, express. Exact = 139.755 -> 139.76 with either
   rule, but in double the value is just below .755, so today's code returns **139.75**.
The per-line `Math.Round(h, 2)` is not a cause (handling is always whole cents), but it is
"rounding in the middle" and will be removed as part of "round once".

## The change (src/Shipping.Core/ShippingCostCalculator.cs only)
- Keep `public double Calculate(Order)` and all model classes unchanged.
- Money accumulator `total` becomes `decimal`; handling uses `2.35m`, `0.85m`, `7.5m`; base-band
  constants become decimal literals; `(weight - 5) * 0.45` becomes `((decimal)weight - 5m) * 0.45m`
  (the same for the 20+ band: `((decimal)weight - 20m) * 0.38m`). Convert **before** subtracting (critic #1). Express `* 1.65m`; GOLD `* 0.12m` / `* 0.05m`.
- **Weight stays `double`**, summed exactly as today, so band selection is unchanged (see risks).
- Remove the per-line `Math.Round(h, 2)`.
- After GOLD and the promo check (the promo `return 0` stays where it is, so it wins over the
  surcharge): `if (IsRemote(order.PostalCode)) total += Math.Max(total * 0.15m, 10m);`
- `return (double)Math.Round(total, 2, MidpointRounding.AwayFromZero);`
- `private static bool IsRemote(string pc)`: null/whitespace -> false; otherwise check the first
  character of `pc.Trim()` with `char.ToUpperInvariant(...)`, true for 'X' or 'Y'.

## Characterization tests to pin first (must pass on old code), file CharacterizationTests.cs
| case | expected today |
|---|---|
| null order | throws ArgumentNullException |
| empty lines / null lines | 0 |
| 1 x 0.5 kg | 7.84 |
| 1 x 1 kg (band edge) | 7.84 |
| 1 x 5 kg (band edge) | 10.84 |
| 1 x 20 kg (band edge) | 22.59 |
| 5 x 5 kg (25 kg band) | 27.89 |
| 2 x 1 kg fragile | 14.69 |
| 1 x 10 kg oversize | 25.59 |
| express 1 x 2 kg | 17.89 |
| GOLD 10 x 0.1 kg (5%) | 14.72 |
| GOLD 50 x 0.01 kg (5%) | 47.02 |
| GOLD 51 x 0.01 kg (12%) | 44.30 |
| GOLD 60 x 0.1 kg | 58.47 |
| promo: subtotal 500, 2 kg | 0 |
| promo blocked by weight 31 kg | 26.77 |
| promo blocked by express | 17.89 |
| double weight-band quirk: GOLD express, 20 lines x 5 x 0.01 kg | 137.93 (stays: out of scope) |
| CustomerTier "gold" lower case gets no discount, 10 x 0.1 kg | 15.49 |
Also pin today's values of the two bug cases (194.20, 139.75) and the midpoint cases 1 x 5.1 kg = 15.88
and 1 x 15.1 kg = 20.38,
marked "changes in SHIP-142"; the fix commit updates them, so the diff shows the intended change.

## New tests per acceptance criterion (file Ship142Tests.cs)
- AC1: covered by the characterization suite staying green (except the 3 flagged cases).
- AC2: express 1 x 100 kg, postal "X0A 0H0": 87.4335 x 1.15 = 100.548525 -> **100.55** (today 87.43);
  plus `[Theory]` variants "y1a", "  X0E", "Y1A 2B3" -> 100.55.
- AC3: 1 x 0.5 kg, postal "Y1A" -> 7.84 + 10 = **17.84**; GOLD 60 x 0.1 kg + "X" -> 58.4672 + 10 = **68.47**.
- AC4: subtotal 500, 2 kg, postal "X0A" -> **0**.
- AC5: the 139.75 -> **139.76** case and the 194.20 -> **194.21** case (GOLD, express, many lines).
- AC6: 1 x 5.1 kg, no express: exact 15.885 -> **15.89** (half-up); 1 x 15.1 kg: 20.385 -> **20.39**.
- Rule order (critic #2): GOLD + express 1 x 100 kg + "X0A": 83.061825 x 1.15 -> **95.52**.
- Promo blocked (critic #3): subtotal 500, 1 x 31 kg, "Y1A" -> **36.77**; subtotal 500, express 2 kg, "Y1A" -> **27.89**.
- Floor boundary (critic #4): 1 x 135.99 kg "X" (15% = 9.99993, floor) -> **76.67**; 1 x 136.20 kg "X"
  (15% = 10.0119) -> **76.76**.
- AC7: `[Theory]` null, "", "   ", "K1A 0B1", "AX1", "1X" -> same as the non-remote charge (7.84).
- AC8: covered by the characterization tests (null throws, empty -> 0).

## Risks
- Weight-band quirk: if weight moved to decimal too, some orders would jump by dollars (the 137.93 case
  would become 133.57). Mitigation: weight stays double and the quirk is pinned. Reported out of scope.
- Every order on an exact half cent moves up by 1 cent (accepted in the spec). Callers comparing
  against stored historical charges may see 1-cent differences.
- (decimal)double conversion: `(decimal)weight` rounds to 15 significant digits, which removes the
  summation noise from the money term (band selection still uses the double). Subtracting in double first
  would *amplify* the noise (5.1 - 5 = 0.0999...96), hence convert first.
- NaN/infinite/huge weight: `(decimal)` throws OverflowException where today's code returns NaN/garbage.
  Accepted (no valid charge either way); recorded, not pinned.
- The surcharge is computed on the unrounded charge; the $10 floor is compared unrounded (spec rule 2).
- `CustomerTier` comparison stays case-sensitive (out of scope).

## Plan critique
See `03_plan_critique.md`: APPROVE WITH CHANGES; all 8 points accepted and folded in above.

## Decision (checkpoint 1)
2026-11-12: **Approved** by the human as written (including: weight-band quirk left as-is and pinned; NaN/infinite weight now throws).
