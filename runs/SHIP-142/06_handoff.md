# SHIP-142 — Handoff for sign-off

Branch: `SHIP-142-remote-surcharge-rounding` (on top of main, not pushed)
```
e7ea435 test: pin current behaviour
92a3b09 fix: exact decimal money maths, round once half-up (SHIP-142)
deef5f8 feat: remote-area surcharge for X/Y postal codes (SHIP-142)
a87ca2a test: address review findings (SHIP-142)
(+ docs commit with this handoff)
```

## What changed and why
- `src/Shipping.Core/ShippingCostCalculator.cs` (the only production file changed; public API unchanged):
  - **Cent bug:** money is calculated in `decimal` (was `double`), the per-line rounding is removed, and the result
    is rounded once at the end with `MidpointRounding.AwayFromZero` (was banker's rounding). Root cause: `double`
    noise (139.755 came out as 139.75) and banker's rounding of exact half cents (194.205 came out as 194.20).
    Weight stays `double`, so weight-band selection is unchanged.
  - **Remote surcharge:** for postal codes starting with X/Y (trimmed, any case), add `max(15% of the charge after
    express + GOLD, $10)`. The free-shipping promo still returns $0.
- Tests: `CharacterizationTests.cs` (pins legacy behaviour), `Ship142Tests.cs` (acceptance criteria).

## Acceptance criteria -> tests
| AC | Test(s) |
|---|---|
| AC1 non-remote unchanged (except rounding) | all of `CharacterizationTests` (unchanged since commit e7ea435) |
| AC2 15% surcharge | `Ship142Tests.AC2_Remote_Adds15Percent` (5 postal-code variants), `AC2_Remote_SurchargeOnChargeAfterExpressAndGold` |
| AC3 $10 minimum | `AC3_Remote_MinimumTenDollars`, `AC3_Remote_MinimumTenDollars_Gold`, `AC3_Remote_FloorBoundary` |
| AC4 promo wins | `AC4_Remote_FreeShippingPromo_StaysZero`, `AC4_Remote_PromoBlockedByWeight_PaysSurcharge`, `AC4_Remote_PromoBlockedByExpress_PaysSurcharge` |
| AC5 Finance GOLD+express case | `AC5_GoldExpress_ManyLines_DoubleNoiseRemoved`, `AC5_GoldExpress_ManyLines_MidpointRoundsUp` |
| AC6 half-up | `AC6_HalfCent_RoundsUp` (5.1 kg, 15.1 kg) |
| AC7 not remote | `AC7_NotRemote_NoSurcharge` (null, "", "   ", "K1A 0B1", "AX1", "1X", "Z1A") |
| AC8 null/empty | `CharacterizationTests.NullOrder_Throws`, `NullLines_CostsNothing`, `SmokeTests.EmptyOrder_CostsNothing` |

## Review findings
- Fixed: floor-boundary test comment overclaimed (corrected); non-finite weight behaviour now pinned (`NonFiniteWeight_Throws`).
- Rejected: "empty order untested", already covered by `SmokeTests.EmptyOrder_CostsNothing`.
- Details: `04_reviews.md`. Both reviewers: APPROVE.

## Proof
Fresh clone: build 0 warnings / 0 errors; `Passed! - Failed: 0, Passed: 46, Total: 46` (see `05_proof.md`).

## Behaviour changes to tell downstream consumers / Finance
- Any order whose exact charge lands on a half cent (or whose `double` value carried noise) can now differ by
  1 cent, not only GOLD+express. E.g. 1 x 5.1 kg: 15.88 -> 15.89.
- A NaN/infinite weight now throws `OverflowException` (it used to return NaN).

## Out of scope (noticed, not fixed)
1. **Weight-band `double` summation bug (worth a ticket):** 20 lines x qty 5 x 0.01 kg sums to 1.0000000000000007 kg,
   which falls into the 1-5 kg band. A GOLD express order is overcharged **$4.36** (137.93 vs 133.57). Pinned by
   `CharacterizationTests.WeightBand_DoubleSummationQuirk_IsKept`.
2. No validation of Quantity/WeightKg: negative quantities give negative raw totals (a remote one becomes 8.49 via the
   $10 floor), and the int `count` can overflow.
3. `CustomerTier` comparison is case-sensitive ("gold" gets no discount); pinned.
4. `Calculate` returns `double`; `SubtotalAmount`/`WeightKg` are `double`. Moving the public API to decimal would be a
   separate change.

## Commands for the human (the agent does not merge or push)
```
git switch main
git merge --no-ff SHIP-142-remote-surcharge-rounding
dotnet test ShippingDemo.slnx -v q
git push origin main     # or push the branch and open a PR instead
```
