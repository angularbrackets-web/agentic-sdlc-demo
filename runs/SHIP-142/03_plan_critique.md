# SHIP-142 — Plan critique (plan-critic subagent, fresh context)

**Verdict: APPROVE WITH CHANGES**

## Gaps
- **AC6 would fail as planned (blocker).** Plan line 17 does the subtraction in `double` and then converts:
  `(decimal)(weight - 5)`. For 5.1 kg, `5.1 - 5 = 0.09999999999999964` in double, and the total rounds to 15.88,
  not 15.89. **Fix:** `((decimal)weight - 5m) * 0.45m` (the same for the 20 kg band). Band selection stays on double.
- No test checks the rule order with the surcharge (remote + express + GOLD with a surcharge of at least $10).
- No test covers a remote order where the promo is blocked (weight over 30, or express).
- No floor-boundary test (15% just below or above $10).

## Risks
- `(decimal)double` throws `OverflowException` for NaN, infinite or huge weights; today's code returns a value.
  Accept and record, or pin.
- 194.205 case: summed-weight noise may survive conversion. Check the actual value.
- Rounding changes reach unrelated orders; list them in the handoff.

## Tests
- Pin the lower-case "gold" value as a concrete number.
- Add a 1 x 15.1 kg case (subtraction noise).

## Responses (verified by running the planned logic in a scratch project)
| # | Point | Decision |
|---|---|---|
| 1 | Convert weight before subtracting | **Accepted.** Confirmed: as written, 5.1 kg -> 15.88; fixed -> 15.89. The risk note is corrected. |
| 2 | remote + express + GOLD test | **Accepted.** GOLD express 100 kg "X0A": 83.061825 x 1.15 -> 95.52 (today 83.06) |
| 3 | promo-blocked remote tests | **Accepted.** 31 kg "Y1A" subtotal 500 -> 36.77; express "Y1A" subtotal 500 -> 27.89 |
| 4 | floor-boundary test | **Accepted.** 135.99 kg "X": 15% = 9.99993 -> floor -> 76.67; 136.20 kg "X": 15% = 10.0119 -> 76.76 (the floor would give 76.75) |
| 5 | overflow on NaN/infinite weight | **Accepted, recorded (not pinned):** today NaN weight returns NaN, which isn't a valid charge either; under the new code it throws. Flagged for the human at checkpoint 1. |
| 6 | 194.205 noise | **Checked:** the planned logic gives 194.21 (pre-round 194.205000). OK. |
| 7 | pin lower-case "gold" | **Accepted:** 15.49 (no discount). |
| 8 | 15.1 kg case | **Accepted:** today 20.38, exact 20.385 -> 20.39. Added to the "changes in SHIP-142" list. |
