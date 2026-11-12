# Shipping demo: agent instructions (ADVICE layer)

This file is guidance. The hard rules are enforced separately in `.claude/settings.json`
(deny rules) and `.claude/hooks/` (no commits on main, build after every C# edit, tests must pass before finishing).

## What this is
A small legacy C# library that calculates shipping charges.
- Code: `src/Shipping.Core/ShippingCostCalculator.cs` (legacy, ~2014, almost no tests)
- Tests: `tests/Shipping.Core.Tests` (xUnit)
- Tickets: `tickets/`; each ticket run leaves its paper trail in `runs/<ticket-id>/`

## Commands
- Build: `dotnet build ShippingDemo.slnx -v q`
- Test: `dotnet test ShippingDemo.slnx -v q`

## House rules
- Work tickets with the `/ticket-to-pr` skill.
- Before changing legacy behaviour, pin today's behaviour with characterization tests.
- Money: no new `double` arithmetic for money; round once, at the end, unless the ticket says otherwise.
- Change only what the ticket asks for; list anything else you notice as "out of scope" instead of fixing it.
- Out-of-scope bugs you find: pin today's (wrong) behaviour with a characterization test named after the quirk
  (e.g. `WeightBand_DoubleSummationQuirk_IsKept`), with a comment showing the impact, and list it in the handoff
  as a candidate ticket. Don't fix it.
- "Done" means evidence: paste the exact command and its output, not "tests pass".
- In anything written to `runs/`, use repo-relative paths only (no home directories, no emails).
