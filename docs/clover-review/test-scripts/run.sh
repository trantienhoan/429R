#!/bin/sh
# usage: run.sh NAME [TIMEOUT]  - _lib.cs + NAME.cs as one method body
T=C:/Users/Admin/AppData/Local/Temp/claude/s/176439295004/scratchpad/ct
cat "$T/_lib.cs" "$T/$1.cs" > "$T/_run.cs"
sh "$T/ev.sh" "$T/_run.cs" "${2:-60}"
