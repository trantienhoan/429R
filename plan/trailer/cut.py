from pathlib import Path
import subprocess as sp,sys,re
root=Path(__file__).resolve().parents[2]
src=Path(sys.argv[1])
out=Path(__file__).parent
logo=next((root/'Assets/Images/go_to_steam').rglob('library_logo_1280x720_F.png'))
music=root/'plan/music/Heroic-Combat/Boss/Last-Stand.wav'
shots=[(1455,3),(781,3),(808.6,3),(1560,3),(1608.4,3),(1184,3),(1711,3),(2214,3),(1682,3),(1822,3),(1911,3),(1957,6)]
cmd=['ffmpeg','-loglevel','error','-n','-filter_complex_threads','5']
filters=[]
for i,(t,d) in enumerate(shots):
 assert t>=720
 cmd+=['-threads','2','-ss',str(t),'-t',str(d+.1),'-i',str(src)]
 filters.append(f'[{i}:v]setpts=PTS-STARTPTS,fps=60,trim=end_frame={d*60},settb=1/60,setpts=N,setsar=1[v{i}]')
n=len(shots)
cmd+=['-loop','1','-framerate','60','-t','3.1','-i',str(logo),'-i',str(music)]
filters+=[''.join(f'[v{i}]' for i in range(n))+f'concat=n={n}:v=1:a=0,eq=gamma=1.13:saturation=1.1[play]',
'color=c=0x091521:s=1920x1080:r=60:d=3[bg]',
f'[{n}:v]scale=1160:-2,format=rgba[mark]',
"[bg][mark]overlay=(W-w)/2:(H-h)/2-65:shortest=1,drawtext=fontfile='C\\:/Windows/Fonts/arialbd.ttf':text='F O U R   T W E N T Y   K N I G H T':fontsize=43:fontcolor=0xffeaba:x=(w-tw)/2:y=838,fade=t=out:st=2.62:d=0.38[card]",
'[play][card]concat=n=2:v=1:a=0,format=yuv420p[vout]',
f'[{n+1}:a]atrim=end=42,volume=4dB,afade=t=out:st=39:d=3[music]']
effects=[(.78,'weapon_swing_1'),(1.02,'fist_bump_punch'),(2.1,'Snowman_Punch_Cartoon_Small'),(4.20,'weapon_swing_2'),(4.52,'wood_furniture_break_1'),(6.3,'wood_furniture_break_2'),(8.6,'weapon_swing_3'),(10.7,'bug_get_hit_1'),(12.6,'fist_bump_punch'),(13.2,'bug_get_hit_3'),(15.6,'Clear,_resonant_bell_1'),(18.3,'bat_hit_1'),(19.3,'bat_hit_3'),(20.45,'magic_arrow_hit_1'),(21.1,'magic_bow_draw'),(22.4,'magic_bow_shoot_1'),(24.2,'whoosh'),(27.3,'A_magical_glowing'),(31.3,'weapon_swing_1'),(31.95,'bug_get_hit_2'),(33,'pumpkin_boss_laugh_2'),(34.38,'weapon_swing_2'),(34.55,'Snowman_Punch_Cartoon'),(36.95,'pumpkin_boss_attack'),(38.65,'weapon_swing_1'),(39,'Clear,_resonant_bell_2')]
for j,(t,name) in enumerate(effects):
 file=root/'Assets/Audio/SFX'/(name+'.wav')
 cmd+=['-i',str(file)]
 result=sp.run(['ffmpeg','-hide_banner','-i',str(file),'-af','volumedetect','-f','null','-'],capture_output=True,text=True)
 peak=float(re.search('max_volume: ([-.0-9]+)',result.stderr)[1])
 gain=(-12 if 'boss' in name or 'bell' in name else -9)-peak
 filters.append(f'[{n+2+j}:a]aresample=48000,aformat=channel_layouts=stereo,atrim=end=2,afade=t=out:st=1.55:d=0.45,volume={gain}dB,adelay={round(t*1000)}:all=1[s{j}]')
filters.append('[music]'+''.join(f'[s{j}]' for j in range(len(effects)))+f'amix=inputs={len(effects)+1}:duration=first:normalize=0,alimiter=limit=0.91:level=0:latency=1[aout]')
cmd+=['-filter_complex',';'.join(filters),'-map','[vout]','-map','[aout]','-threads','12','-c:v','libx264','-preset','veryfast','-b:v','20M','-maxrate','31M','-bufsize','42M','-r','60','-g','120','-c:a','aac','-ar','48000','-b:a','192k','-movflags','+faststart','-t','42',str(out/'429-Steam-Gameplay.mp4')]
sys.exit(sp.call(cmd))
