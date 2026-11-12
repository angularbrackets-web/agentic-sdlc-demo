#!/usr/bin/env bash
# ENFORCED DEFINITION OF DONE: the agent may not finish while tests are red.
# Stop hook. Exit 2 = "you can't stop yet", with the failing tests as the reason.
input=$(cat)
# Loop protection: if we already blocked once in this stop cycle, let it stop.
if [ "$(echo "$input" | jq -r '.stop_hook_active // false')" = "true" ]; then exit 0; fi
cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0
# Only check when C# code has changed (keeps question-and-answer turns fast).
changed=$( { git diff --name-only HEAD 2>/dev/null; git ls-files --others --exclude-standard; } | grep -E '\.cs$' )
[ -z "$changed" ] && exit 0
DOTNET="$HOME/.dotnet/dotnet"; [ -x "$DOTNET" ] || DOTNET=dotnet
out=$(timeout 300 "$DOTNET" test ShippingDemo.slnx -v q -nologo 2>&1)
if [ $? -ne 0 ]; then
  echo "Tests are failing, so the work is not done. Fix them (or explain to the human why) before stopping:" >&2
  echo "$out" | grep -E '\[FAIL\]|Failed!|error' | head -20 >&2
  exit 2
fi
exit 0
