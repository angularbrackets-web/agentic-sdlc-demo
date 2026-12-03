#!/usr/bin/env bash
# ENFORCED RULE: no commits on main, no pushes, no merges. Work happens on a branch;
# merging and pushing are the human's sign-off steps.
# PreToolUse hook for Bash. Exit 2 = block the command and tell the agent why.
input=$(cat)
cmd=$(echo "$input" | jq -r '.tool_input.command // ""')
# Drop heredoc bodies (text being written to a file, e.g. `cat > f <<'EOF' ... EOF`) so prose that
# mentions "git merge" isn't mistaken for a command. Bodies fed to a shell (`bash <<EOF`, `cat <<EOF | sh`) are kept.
cmd=$(printf '%s\n' "$cmd" | awk '
  skip { if ($0 ~ "^[[:space:]]*" term "[[:space:]]*$") skip = 0; next }
  { print
    if (match($0, /<<-?[[:space:]]*["\047]?[A-Za-z_][A-Za-z0-9_]*/) && $0 !~ /(^|[^[:alnum:]_])(ba|z|da|k)?sh([[:space:]][^<]*)?<</ && $0 !~ /[|][[:space:]]*(sudo[[:space:]]+)?(ba|z|da|k)?sh([[:space:]]|$)/) {
      t = substr($0, RSTART, RLENGTH); sub(/^<<-?[[:space:]]*["\047]?/, "", t); term = t; skip = 1 } }')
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
