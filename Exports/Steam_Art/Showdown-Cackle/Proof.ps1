Push-Location "$PSScriptRoot/Upload"
try {
ffmpeg -v error -y -i Main_Capsule_1232x706.png -i Vertical_Capsule_748x896.png -i Small_Capsule_462x174.png -i Icon_App_184x184.jpg -i Library_Hero_3840x1240.png -filter_complex "[0:v]scale=690:396[a];[1:v]scale=483:578[b];[2:v]scale=462:174[c];[3:v]scale=174:174[d];[4:v]scale=1188:384[e];[a][b][c][d][e]xstack=inputs=5:layout=0_0|705_0|0_410|516_410|0_600:fill=0x0A1323,pad=1220:1016:16:16:0x0A1323,format=rgb24" ../Showdown.png
} finally {Pop-Location}

