# unity.sh <Class.Method> : hidden Unity run of an editor method, then PlayMaker's prefs back
S=/c/Users/Admin/AppData/Local/Temp/claude/s/530733893845/scratchpad; cd /k/Repository/429R
timeout 595 "/k/Unity/6000.3.10f1/Editor/Unity.exe" -batchmode -projectPath "K:/Repository/429R" -executeMethod $1 -logFile "$(cygpath -w $S/cp_unity.log)"; echo exit $?
grep "error CS\|Shader error" $S/cp_unity.log | sort -u | cut -c1-260 | head -30; grep -E "^\[Dreamland\]|Exception:" $S/cp_unity.log | sort | uniq -c | head -40; cp $S/prefs.now Assets/PlayMaker/Editor/Resources/EditorStartupPrefs.asset
