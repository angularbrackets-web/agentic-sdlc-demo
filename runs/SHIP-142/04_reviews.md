# SHIP-142 — Reviews (parallel, fresh contexts)

## correctness-reviewer — Verdict: APPROVE
Evidence it gathered: ran `dotnet test` (44/44 passed). `git diff e7ea435 HEAD -- tests` shows the tests pinned on
the old code are unchanged; only the five "changes in SHIP-142" values moved to Ship142Tests, now with corrected
values (194.20->194.21, 139.75->139.76, 15.88->15.89, 20.38->20.39, 87.43->100.55). It recomputed several expected
values by hand. Rule order is covered: the promo and GOLD-order tests fail if the surcharge is applied too early.
The AC7 cases rule out Contains, a missing Trim, and an index exception on a blank code.

Findings:
1. [low] CharacterizationTests.cs:25: AC8 "empty lines -> 0" is not tested, only `Lines = null`.
2. [low] Ship142Tests.cs floor-boundary: does not prove "compared on the unrounded charge"; a version that rounds
   the charge first still passes. The comment overclaims.
3. [info] ShippingCostCalculator.cs:38-39: NaN/infinite weight now throws OverflowException; accepted but not pinned.

## security-reviewer — Verdict: APPROVE
1. [low, accepted] `(decimal)weight` throws for NaN/Infinity/|w| > ~7.9e28; `total * 1.65m` can overflow for absurd
   weights. Already accepted in the plan.
2. [low, existing, out of scope] Quantity/WeightKg are not validated: Quantity = -10, 0.5 kg, "X0A" gives a raw
   total of -1.51, which the $10 floor turns into 8.49. Negative input was already nonsense before this change.
   The int `count` can wrap.
3. IsRemote is safe (whitespace check before indexing, culture-invariant, fullwidth lookalikes are not remote).
4. No secrets/PII in tests or runs/; no new dependencies.

## Disposition (each verified by the implementer)
| Finding | Decision |
|---|---|
| C1 empty order | **Rejected**: already covered by `SmokeTests.EmptyOrder_CostsNothing` (`new Order()` -> 0). |
| C2 floor comment | **Accepted**: confirmed. Near the boundary, rounding the charge first and not rounding it differ by less than half a cent, so it can't be observed; on the floor branch, `c + 10` rounds the same either way. Comment corrected; "no rounding before the surcharge" is proven by AC2 (100.55). |
| C3 / S1 overflow | **Accepted**: pinned with `NonFiniteWeight_Throws` (NaN, +Infinity), as approved at checkpoint 1. |
| S2 negative quantity | **Out of scope**: confirmed (8.49), pre-existing invalid input; listed in the handoff. |
