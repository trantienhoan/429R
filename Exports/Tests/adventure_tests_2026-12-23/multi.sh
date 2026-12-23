# multi.sh Test1 Test2 ... : go.sh for each, its log and sheet kept as runs/<Test>.log/.png
S=/c/Users/Admin/AppData/Local/Temp/claude/s/530733893845/scratchpad; mkdir -p $S/runs
for t in "$@"; do bash $S/go.sh $t 3 > $S/runs/$t.log 2>&1; cp $S/cp_unity.log $S/runs/$t.unity.log; cp $S/look.png $S/runs/$t.png 2>/dev/null; rm -rf $S/runs/$t; cp -r $S/shots $S/runs/$t; echo "$t: $(grep -c PASS $S/runs/$t.log) pass, $(grep -c 'FAIL' $S/runs/$t.log) fail, $(tail -1 $S/runs/$t.log | cut -c1-60)"; done
