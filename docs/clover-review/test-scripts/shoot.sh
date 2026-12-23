#!/bin/sh
# usage: shoot.sh NAME TARGET [EYE=1] [MARGIN=1.15] [PRE=file]  - capture into docs/clover-review/screenshots
S=C:/Users/Admin/AppData/Local/Temp/claude/s/176439295004/scratchpad; T=$S/ct
NAME="$1"; TARGET="$2"; EYE="${3:-1}"; MARGIN="${4:-1.15}"; PRE="$5"
{
  echo 'UnityEditor.SessionState.SetString("UIA_DIR", @"K:\Repository\429R\docs\clover-review\screenshots\");'
  echo "UnityEditor.SessionState.SetString(\"UIA_NAME\", \"$NAME\");"
  echo "UnityEditor.SessionState.SetString(\"UIA_TARGET\", \"$TARGET\");"
  echo "UnityEditor.SessionState.SetString(\"UIA_EYE\", \"$EYE\");"
  echo "UnityEditor.SessionState.SetString(\"UIA_MARGIN\", \"$MARGIN\");"
  echo "UnityEditor.SessionState.SetString(\"UIA_FWD\", \"\");"
  [ -n "$PRE" ] && cat "$T/$PRE"
  cat "$S/shot.cs"
} > "$T/_job.cs"
sh $T/ev.sh "$T/_job.cs" 90
