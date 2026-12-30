import subprocess as sp, pathlib as pl, csv, tempfile, concurrent.futures as cf
D=pl.Path(__file__).resolve().parent
R=D.parents[2]
V='D:/Movie/StreamingHere/2026-12-28 00-07-35.mkv'
out=D/'429-Follow-the-Laugh-V5.mp4'
shots=[
(0,1493.65,'A striped hat pops out of a barrel. Separate Barrel Surprise opener.'),
(2,1818.12,'Living Room hunt. Follow the brown hat behind the snowball to the present.'),
(6,1823.10,'Giant bug appears in the furnished room.'),
(7.5,923.1,'Bugs rush the player.'),
(9.75,437.50,'Crowned spider charges the sword.'),
(12,440.40,'Counterattack with sword and shield.'),
(13.5,879.02,'Gold candy glows in the snow.'),
(15,881.03,'Candy pickups.'),
(17.66666667,886.30,'Smash crates.'),
(19.66666667,1821.47,'Bright candy burst beside the present.'),
(21,1170.60,'Seed pieces whirl above the rooftop.'),
(23,1174.23,'Seed descends into the soil.'),
(25,1186.65,'Tree canopy bursts open.'),
(27,1208.75,'Incoming attack by the gate.'),
(29.25,1252.60,'Defend the tree with snowballs.'),
(31.5,1258.41,'Counter from beside the trunk.'),
(33,1322.55,'Crowned face rushes between both weapons.'),
(36,1325.55,'Snow and purple transformation.'),
(38.25,1334.68,'Wide reveal and slam.'),
(40.50,1337.62,'Giant closing in.'),
(42,1387.32,'Face the boss with a candy cane.'),
(43.5,1388.82,'Candy cane counter before the outcome.'),
(45,0,'Clover and Wishlist on Steam')]
evening='D:/Movie/StreamingHere/2026-12-28 21-45-21.mkv'
new={
0:(1079.67,'Barrel Ambush. Striped heads and a clean glove strike.'),
2:(1087.90,'Winged minion comes straight at the player in the Living Room.'),
8:(155.30,'Swing into Box Mountain and expose the bugs.'),
9:(1051.55,'Candy beside the laughing head.'),
12:(1830.82,'The rooftop tree rises in front of the gates.'),
13:(1923.70,'Defend the base of the tree against the swarm.'),
15:(1946.74,'The green canopy catches the blow and fractures.'),
16:(1964.34,'Crowned head framed by the pair of hammers.'),
17:(1967.78,'Thrown hammer strikes and the giant emerges from the snow.'),
18:(1974.55,'Incoming snowballs burst across the arena.'),
19:(1976.80,'The giant advances through the snow.'),
20:(1978.30,'Hammer counter and stun rings.'),
21:(1979.80,'Close hammer strike at the glowing core.')}
for i,(at,label) in new.items():shots[i]=(shots[i][0],at,label)
def source(i):return evening if i in new else V
def tc(s):return '%02d:%05.2f'%(int(s//60),s%60)
def ff(*args):
 sp.run(['ffmpeg','-loglevel','error','-nostdin','-y',*map(str,args)],check=True,cwd=R)
def title(text,size,y):
 return "drawtext=fontfile=/Windows/Fonts/georgiab.ttf:text='%s':fontsize=%d:fontcolor=0xfff4ca:borderw=3:bordercolor=0x081e1b@0.90:shadowx=1:shadowy=3:x=(w-text_w)/2:y=%s"%(text,size,y)
def frames(i):return round((shots[i+1][0] if i+1<len(shots) else 48)*60)-round(shots[i][0]*60)
with (D/'429-Selects.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f);w.writerow(['Review in','Review out','Source in','Source out','Frames','Description','File'])
 for i,(t,s,n) in enumerate(shots):
  u=frames(i)/60;w.writerow([tc(t),tc(t+u),tc(s) if s else '',tc(s+u) if s else '',frames(i),n,source(i) if s else 'Steam_Images/Clover/429-Clover.png'])
assert sum(map(frames,range(len(shots))))==2880
with tempfile.TemporaryDirectory(dir=D) as tmp:
 p=pl.Path(tmp)
 def video(i):
  t,s,n=shots[i]
  if s:
   fx='scale=1920:1080:flags=lanczos,setsar=1,fps=60,format=yuv420p'
   if i<2:fx+=','+title('FIND THE LAUGHING SNOW HEAD',56,'h-150')
   if i in [10,11,12]:fx+=','+title('PROTECT THE GREEN',60,'h-150')
   if i in [18,19]:fx+=','+title('FIGHT TO THE END',60,'h-150')
   args=['-threads',3,'-ss',s,'-i',source(i),'-vf',fx]
  else:
   args=['-f','lavfi','-i','color=c=0x072725:s=1920x1080:r=60','-i','Steam_Images/Clover/429-Clover.png','-filter_complex',"[1:v]scale=1216:608[logo];[0:v][logo]overlay=(W-w)/2:119,"+title('Wishlist on Steam',80,'802')+',format=yuv420p']
  ff('-filter_threads',2,*args,'-an','-frames:v',frames(i),'-c:v','libx264','-threads',3,'-preset','veryfast','-crf',17,'-video_track_timescale',60000,p/f'{i}.mp4')
  print(i,flush=True)
 with cf.ThreadPoolExecutor(3) as pool:list(pool.map(video,range(len(shots))))
 (p/'cuts.txt').write_text(''.join("file '%d.mp4'\n"%i for i in range(len(shots))))
 calm='plan/music/Christmas-Vol1/WAV/01-The-Knight-Before-Christmas.wav'
 fast='plan/music/Heroic-Combat/Boss/Last-Stand.wav'
 tracks=[(0,calm,.11,5.50,.9,.15),(6,fast,0,9,.72,.13),(15,calm,.11,11.75,.88,.4),(27,fast,18,6,.72,.13),(36,fast,24,12,.80,1.6)]
 for start,name,vol,dur in [(0.05,'laughing_pumpkin_1',.72,1.6),(0.64,'weapon_swing_1',.52,.6),(3.45,'wood_furniture_break_1',.43,1),(4.78,'laughing_pumpkin_1',.67,1.15),(6,'whoosh',.5,.7),(8.85,'bug_get_hit_1',.62,.85),(11.24,'weapon_swing_2',.68,.7),(11.68,'bug_get_hit_2',.63,.85),(14.1,'Clear,_resonant_bell_2',.43,1.3),(15.57,'om_nom_nom',.84,1.9),(18.84,'wood_furniture_break_2',.58,1.3),(20.27,'om_nom_nom',.62,1.2),(21.32,'A_magical_glowing',.65,3.3),(25.73,'whoosh',.53,.8),(27,'explosion_small_1',.42,1),(29.94,'bug_get_hit_1',.63,.75),(32.86,'pumpkin_boss_laugh_2',.95,3.5),(32.68,'wood_furniture_break_1',.38,.7),(35.84,'whoosh',.55,.55),(36.60,'explosion_medium_1',.68,1.5),(39.38,'explosion_big_1',.6,1.5),(42.52,'whoosh',.63,.95),(44.82,'explosion_medium_2',.62,1.5),(46.55,'laughing_pumpkin_1',.54,1.35)]:
  tracks.append((start,'Assets/Audio/SFX/'+name+'.wav',0,dur,vol,.1))
 args=[];fx=[]
 for i,(t,file,off,dur,vol,fade) in enumerate(tracks,1):
  args+=['-ss',off,'-t',dur,'-i',file]
  fx.append(f'[{i}:a]aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo,asetpts=PTS-STARTPTS,afade=t=in:d=0.006,afade=t=out:st={dur-fade}:d={fade},volume={vol},adelay={round(t*1000)}:all=1[a{i}]')
 fx.append(''.join(f'[a{i+1}]' for i in range(len(tracks)))+f'amix=inputs={len(tracks)}:normalize=0,alimiter=limit=0.74:level=false:latency=1,atrim=duration=48[mix]')
 ff('-f','concat','-safe',0,'-i',p/'cuts.txt',*args,'-filter_complex',';'.join(fx),'-map','0:v','-map','[mix]','-c:v','copy','-c:a','aac','-b:a','224k','-movflags','+faststart',out)


