#!/bin/sh
# usage: ev.sh FILE [TIMEOUT]  - runs a C# method body in the hidden Unity, prints the result or error
U=C:/Users/Admin/AppData/Local/Unity/bin/unity.exe
F=$(cygpath -w "$1")
$U command --no-banner --json --project-path "K:\\Repository\\429R" --timeout "${2:-60}" eval_file --file "$F" 2>&1 | grep -E '"result": |"error|"message"|diagnostic' | head -6
