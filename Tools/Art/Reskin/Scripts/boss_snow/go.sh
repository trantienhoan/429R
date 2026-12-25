# go.sh: builds and photographs the three bosses, all at once.  LOOK=Green go.sh: the green ones
BL="G:/steam/steamapps/common/Blender/blender.exe"; cd "$(dirname "$0")"
one(){ { "$BL" -b --factory-startup --python boss.py -- $1 $LOOK 2>&1 | grep '^##\|Error\|line [0-9]'; "$BL" -b --factory-startup --python view.py -- $1 $LOOK 2>&1 | grep 'Error\|line [0-9]'; } | sed "s/^/$1 /"; }
for b in ${@:-Spider Cockroach Bee}; do one $b & done; wait
python - $LOOK <<'P'
import sys; from PIL import Image
G='Green' in sys.argv; D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/boss/'+('green/' if G else ''); S=Image.new('RGB',(2560,2560),(30,30,34))
for r,b in enumerate(('spider','cockroach','bee')):
    for c,n in enumerate('abcd'):
        try: S.paste(Image.open(D+f'{b}/v_{n}.png').convert('RGB'),(c*640,r*640))
        except FileNotFoundError: pass
    try: S.paste(Image.open(D+f'{b}/tex/{b.capitalize()}_Snow_Boss{"_Green" if G else ""}_Body.png').convert('RGB'),(r*640,1984))
    except FileNotFoundError: pass
S.resize((1600,1600),Image.LANCZOS).save(D+'all.jpg',quality=90)
P
