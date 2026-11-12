#!/usr/bin/env bash
# ENFORCED FEEDBACK: after the agent edits C# code, build right away so mistakes surface
# immediately instead of at the end. PostToolUse hook for Edit/Write.
# It can't undo an edit; exit 2 sends the build errors back to the agent to fix.
input=$(cat)
file=$(echo "$input" | jq -r '.tool_input.file_path // ""')
case "$file" in *.cs|*.csproj) ;; *) exit 0 ;; esac
cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0
DOTNET="$HOME/.dotnet/dotnet"; [ -x "$DOTNET" ] || DOTNET=dotnet
out=$(timeout 120 "$DOTNET" build ShippingDemo.slnx --no-restore -v q -nologo 2>&1)
if [ $? -ne 0 ]; then
  echo "Build failed after editing $file. Fix these errors before continuing:" >&2
  echo "$out" | grep -E 'error' | sort -u | head -20 >&2
  exit 2
fi
exit 0
