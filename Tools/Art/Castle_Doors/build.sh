# paints the atlas, builds the model (.blend + FBX); then: sh build.sh pictures-folder  for a look at it
cd "$(dirname "$0")"; B="E:/Steam/steamapps/common/Blender/blender.exe"
[ "$2" = nopaint ] || uv run --python 3.12 --with numpy --with pillow python paint.py
"$B" -b --factory-startup -P model.py 2>&1 | grep "OVER\|OFF\|Error\|error\|Traceback\|line\|totals"
[ -n "$1" ] || exit 0
O=$1; V=""
for p in "a1 0 -4.2 1.05 0 0 1.05 60" "a2 2.2 -4.2 1.05 2.2 0 1.05 60" "a3 4.4 -4.2 1.05 4.4 0 1.05 60" "a4 7.7 -5.2 1.05 7.7 0 1.05 60" "a5 11 -4.2 1.05 11 0 1.05 60" "a6 15.4 -4.2 1.05 15.4 0 1.05 60"; do set -- $p; n=$1; shift; V="$V + $O/$n.png $* 900 900 ${STAGE:-0}"; done
"$B" -b Castle_Doors.blend -P look.py -- ${V# + } 2>&1 | grep -i "error"
