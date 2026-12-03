# agentic-sdlc-demo

## What this is

A small sandbox that shows how I work with coding agents (Claude Code) on a legacy codebase.

The code is a made-up legacy C# shipping calculator (`src/Shipping.Core/ShippingCostCalculator.cs`,
written to look like it's from ~2014, with almost no tests). The ticket in `tickets/SHIP-142.md` is
made up too. Both are demo material. The interesting part is the setup around them and the paper
trail one ticket left behind.

## How the setup works

I split the rules into two layers: advice the agent should follow, and rules that are enforced
whether it follows the advice or not.

**Advice: `CLAUDE.md`.** What the project is, the build and test commands, and house rules: pin
today's behaviour with characterization tests before changing legacy code, no new `double` maths for
money, change only what the ticket asks for, pin out-of-scope bugs with a test instead of fixing them,
"done" means pasted command output, and no home paths or emails in anything written to `runs/`.

**Enforced: `.claude/settings.json`.**

- Deny rules: `git push`, `git merge`, `git reset --hard`, `rm -rf`, and reading `.env`, `.env.*` and
  `secrets/**`.
- Allow rules (no prompt): `dotnet build/test/restore` and the everyday git commands (`status`, `diff`,
  `log`, `branch`, `switch -c`, `add`, `commit`, `clone`).
- Machine-specific settings go in `.claude/settings.local.json`, which is git-ignored, as is `.env*`.

**Enforced: hooks in `.claude/hooks/`.**

- `block-main-commit.sh` (before every Bash command): blocks `git push` and `git merge`, and blocks
  `git commit` while on `main` or `master`. Pushing and merging are my sign-off steps, not the agent's.
  It skips heredoc text being written to a file, so a handoff note that mentions `git merge` isn't
  blocked (that was a false block in the first run, fixed afterwards).
- `build-after-edit.sh` (after every Edit/Write of a `.cs` or `.csproj` file): builds the solution and
  sends any errors straight back to the agent, so mistakes show up right away and not at the end.
- `tests-must-pass.sh` (when the agent tries to finish): if any `.cs` file changed, runs the tests and
  refuses to let the agent stop while they fail.

**Reviewers: three subagents in `.claude/agents/`.** Each starts with a fresh context, is read-only and
has one job:

- `plan-critic` reviews the plan before any code is written (gaps, risks, missing tests).
- `correctness-reviewer` checks the finished change against the spec and whether the tests really
  prove it. It can run build and tests.
- `security-reviewer` looks at input handling, overflow, culture issues, secrets and new dependencies.

**The workflow: `/ticket-to-pr` (`.claude/skills/ticket-to-pr/SKILL.md`).** The agent asks me questions
until the ticket is clear, writes a spec with numbered acceptance criteria, writes a plan, runs the plan
critic, then **checkpoint 1: I approve the plan** before any code changes. Then: pin current behaviour
with characterization tests on a new branch, build test-first in small commits, run the correctness and
security reviewers in parallel, check each finding, prove it on a fresh clone, write a handoff, and stop
at **checkpoint 2: I review and decide whether to merge**. Every step writes to `runs/<ticket-id>/`.
After the run I turn real lessons into changes to the setup (the `chore/agent-setup-lessons` commit is
one of those).

## One ticket run: SHIP-142

SHIP-142 asks for a remote-area surcharge (postal codes starting with X or Y: 15% of shipping, at least
$10) and a fix for 1-cent differences Finance sees on large orders.

The agent's work is not on `main`. It's on the branch `SHIP-142-remote-surcharge-rounding` and its pull
request, so it can be reviewed as it came out of the run. I review it before it gets merged.

Where to look on that branch, in `runs/SHIP-142/`:

- `01_spec.md`: the agreed rules and 8 acceptance criteria. Before asking questions the agent compared
  the calculator with exact decimal maths on 200,000 random orders to find where the cent differences
  come from: `double` noise and banker's rounding on exact half cents.
- `02_plan.md`: root cause with worked examples, the tests to pin first, a test per acceptance
  criterion, risks, and my approval at checkpoint 1.
- `03_plan_critique.md`: the plan critic found a real bug in the plan. The plan converted
  `(weight - 5)` to decimal after subtracting in `double`; for 5.1 kg that gives 0.0999...96 and a
  result of 15.88 instead of 15.89, so the half-cent test would have failed. It also pointed out
  missing tests for rule order, a remote order where the free-shipping promo doesn't apply, and the $10
  floor boundary. The agent checked each point in a scratch project before folding it into the plan.
- `04_reviews.md`: both reviewers approved. The correctness reviewer diffed the tests against the
  "pin current behaviour" commit (`e7ea435`) to confirm the pinned tests weren't edited to pass. The only
  values that moved were the five flagged in the plan as "changes in SHIP-142", which moved to
  `Ship142Tests.cs` with the corrected values. One finding was rejected with a reason (empty order was
  already covered), one test comment that overclaimed was fixed, and non-finite weights got a test.
- `05_proof.md`: build and tests on a fresh clone of the branch: 46 passed, 0 failed.
- `06_handoff.md`: what changed, acceptance criteria mapped to test names, behaviour changes to tell
  Finance about, and out-of-scope findings.

One out-of-scope bug was pinned, not fixed: total weight is summed in `double`, so 20 lines x 5 x 0.01 kg
comes to 1.0000000000000007 kg and lands in the 1-5 kg band, overcharging a GOLD express order by $4.36.
The test `WeightBand_DoubleSummationQuirk_IsKept` keeps today's value and the handoff lists it as a
candidate ticket.

## How to run

You need the .NET 10 SDK (the projects target `net10.0`, and the `.slnx` solution format needs a recent
SDK). I used 10.0.403.

```
dotnet build ShippingDemo.slnx -v q
dotnet test ShippingDemo.slnx -v q
```

On `main` there is one smoke test; on the SHIP-142 branch there are 46 tests.

To use the agent setup you need Claude Code, plus `bash`, `git` and `jq` (the hooks read their input
with `jq`). The hooks look for `dotnet` at `~/.dotnet/dotnet` first, then on `PATH`. Then run
`/ticket-to-pr SHIP-142` from the repo root.

## Honest limits

- The codebase is tiny and the ticket is made up. It shows the workflow, not scale.
- There's one recorded run. One run doesn't prove the setup always catches problems.
- The hooks and deny rules match command text. They stop honest mistakes, not a determined workaround
  (for example `git -C . push` wouldn't match), so they're guard rails, not a sandbox. My review is
  still the last check.
- I built this in a sandbox, so the commits before publishing use a placeholder identity
  (`Demo Developer <demo@example.com>`). I kept that history as-is because the run files refer to
  those commit hashes.

## License

MIT, see `LICENSE`.
