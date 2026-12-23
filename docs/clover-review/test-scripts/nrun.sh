#!/bin/sh
# usage: nrun.sh NAME [TIMEOUT] - _n.cs + NAME.cs as one method body
T=C:/Users/Admin/AppData/Local/Temp/claude/s/176439295004/scratchpad/ct
cat "$T/_n.cs" "$T/$1.cs" > "$T/_nrun.cs"
sh "$T/ev.sh" "$T/_nrun.cs" "${2:-60}"
