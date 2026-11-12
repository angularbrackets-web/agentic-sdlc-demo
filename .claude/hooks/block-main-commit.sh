#!/usr/bin/env bash
# ENFORCED RULE: no commits on main, no pushes, no merges. Work happens on a branch;
# merging and pushing are the human's sign-off steps.
# PreToolUse hook for Bash. Exit 2 = block the command and tell the agent why.
input=$(cat)
cmd=$(echo "$input" | jq -r '.tool_input.command // ""')
cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0

if echo "$cmd" | grep -Eq '(^|[;&| ])git[[:space:]]+(push|merge)([[:space:]]|$)'; then
  echo "Blocked by hook: pushing and merging are human sign-off steps. Stop and hand over to the human." >&2
  exit 2
fi
if echo "$cmd" | grep -Eq '(^|[;&| ])git[[:space:]]+commit([[:space:]]|$)'; then
  branch=$(git branch --show-current 2>/dev/null)
  if [ "$branch" = "main" ] || [ "$branch" = "master" ]; then
    echo "Blocked by hook: no commits on '$branch'. Create a branch first: git switch -c <ticket-id>-<short-name>" >&2
    exit 2
  fi
fi
exit 0
