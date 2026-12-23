# bot.sh Main|Gates : the hidden play-through bot, no time limit
S=/c/Users/Admin/AppData/Local/Temp/claude/s/530733893845/scratchpad; cd /k/Repository/429R
"/k/Unity/6000.3.10f1/Editor/Unity.exe" -batchmode -projectPath "K:/Repository/429R" -executeMethod BotBatch.$1 -logFile "$(cygpath -w $S/bot_$1.log)"; echo exit $?
grep "error CS" $S/bot_$1.log | sort -u | head; cp $S/prefs.now Assets/PlayMaker/Editor/Resources/EditorStartupPrefs.asset; ls -t Exports/Tests/PlayThroughBot_*.md | head -1
