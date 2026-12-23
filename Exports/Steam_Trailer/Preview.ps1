$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$pics=@(Get-ChildItem ../Steam_Screenshots/2026-11-09/*.png | Sort-Object Name)+@(Get-Item ../Steam_Art/v6/prev/full_main_logo.png)
$shots=9,10,11,1,4,2,6,5,12,14,13,15
$frames=24,18,18,36,36,36,36,36,42,24,24,90
$inputs=@()
$filters=@()
$join=''
for($i=0;$i -lt $shots.Length;$i++){
 $inputs+=@('-i',$pics[$shots[$i]-1].FullName)
 $n=$frames[$i]
 $z=if($i -eq 11){'1.035-0.00038*on'}elseif($i%3 -eq 1){"1.10-0.095*on/$n"}else{"1+0.085*on/$n"}
 $finish=if($i -eq 11){",fade=t=out:st=2.65:d=0.35"}else{",eq=gamma=1.23:saturation=1.12"}
 $filters+="[$($i):v]scale=3840:2160:force_original_aspect_ratio=increase,crop=3840:2160,setsar=1,format=yuv444p,zoompan=z='$z':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d=${n}:s=1920x1080:fps=30$finish,format=yuv420p[v$i]"
 $join+="[v$i]"
}
$filters+=$join+'concat=n=12:v=1:a=0[v]'
$audio='enemy_fun_music','fist_bump_punch','bubble_pop_1','magic_arrow_hit_1','pumpkin_boss_laugh','bat_hit_1','magic_arrow_hit_1','pumpkin_boss_laugh','fist_bump_punch','bat_hit_1','magic_arrow_hit_1'
$delay=0,50,800,1400,2010,3300,4600,8050,9450,10200,11000
$mix=''
for($i=0;$i -lt $audio.Length;$i++){
 $inputs+=@('-i',"../../Assets/Audio/SFX/$($audio[$i]).wav")
 $vol=if(!$i){'0.42'}else{'0.8'}
 $filters+="[$($i+12):a]aresample=48000,volume=$vol,adelay=$($delay[$i]):all=1[a$i]"
 $mix+="[a$i]"
}
$filters+=$mix+'amix=inputs=11:duration=first:normalize=0,atrim=duration=14,afade=t=out:st=13:d=1,alimiter=limit=0.80:level=0[a]'
ffmpeg -v error -y @inputs -filter_complex_threads 4 -filter_complex ($filters -join ';') -map '[v]' -map '[a]' -c:v libx264 -preset veryfast -crf 15 -threads 6 -c:a aac -ac 2 -ar 48000 -b:a 192k -movflags +faststart 429-Teaser-Preview.mp4
if($LASTEXITCODE){throw 'Encode failed'}


