---
name: ticket-to-pr
description: Take a ticket from tickets/ to a reviewed, tested branch ready for human sign-off. Grill -> spec -> plan -> plan critic -> HUMAN APPROVES PLAN -> characterization tests -> build on a branch -> parallel reviews -> proof on a fresh clone -> HUMAN SIGN-OFF. Use when the user says "/ticket-to-pr <ticket-id>" or asks to work a ticket.
---

# Ticket to PR

Argument: a ticket id (e.g. `SHIP-142`), read from `tickets/<id>.md`.
Paper trail: write each step's output to `runs/<id>/` (repo-relative paths only, no personal data).
Tell the human which step you are on, in one line, as you go.

## 1. Grill (no code yet)
Read the ticket and the code it points to. List what is unclear or could be read two ways
(business rules, order of rules, rounding, edge cases). Ask the human, at most 4 questions at a time,
using the AskUserQuestion tool when available, each with your recommended answer first.
Repeat until nothing important is unclear (usually 1-2 rounds).
Write `runs/<id>/01_spec.md`: the agreed rules + numbered acceptance criteria + out of scope.

## 2. Plan (high effort)
Write `runs/<id>/02_plan.md`: the root cause (for bugs, with a worked example), the change,
the characterization tests to pin first, the new tests per acceptance criterion, and the risks.

## 3. Plan critic (fresh context)
Run the `plan-critic` subagent with the ticket, spec and plan. Save its report to
`runs/<id>/03_plan_critique.md`. Update the plan for each point you accept; note any you reject and why.

## 4. HUMAN CHECKPOINT 1: approve the plan
Show the human a 5-line summary of the plan and the critic's verdict. Ask: approve, change, or stop.
Do not edit any code before an explicit approval. Record the decision at the end of `02_plan.md`.

## 5. Safety net first
`git switch -c <id>-<short-name>`. Add characterization tests that pin today's behaviour for the
paths you will touch (they must pass on the old code). Run them; commit: "test: pin current behaviour".

## 6. Build (test first)
For each acceptance criterion: write the failing test, make it pass, keep all other tests green.
Hooks build after each edit and block finishing while tests fail: fix what they report.
Commit in small steps on the branch.

## 7. Parallel review (fresh contexts, one lens each)
Run `correctness-reviewer` and `security-reviewer` at the same time, each given the spec and the
branch diff. Save both to `runs/<id>/04_reviews.md`.
Verify each finding yourself before acting (reviewers can overstate). Fix the real ones and add a test
where it makes sense; list rejected findings with the reason.

## 8. Proof on a fresh clone
Clone the branch into a temporary folder (`git clone --branch <branch> file://$PWD "$(mktemp -d)"`),
then build and test there. Save the exact commands and the test summary lines to `runs/<id>/05_proof.md`
(write the temp folder as `<tmp>`).

## 9. HUMAN CHECKPOINT 2: sign-off
Write `runs/<id>/06_handoff.md`: what changed and why, acceptance criteria -> test names, review findings
fixed/rejected, proof, out-of-scope observations, and the exact commands for the human to merge/push.
Then stop. You never merge, push or deploy (hooks and deny rules enforce this).

## After the run
Ask the human: what went well, what didn't? Turn each real lesson into a concrete change
(a CLAUDE.md line, a hook, a test, or an edit to this skill), proposed as a diff for the human to approve.
