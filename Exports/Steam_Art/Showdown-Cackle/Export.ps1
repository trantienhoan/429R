$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
$logo='../../../Steam_Images/Clover/429-Clover.png'
New-Item -Force -ItemType Directory Upload | Out-Null
function Export-Capsule($shot,$file,$width,$x,$y){
    if(!(Test-Path "raw/$shot.png")){return}
    $graph="[1:v]scale=${width}:-1:flags=lanczos,format=rgba,split[a][b];[b]lutrgb=r=3:g=6:b=20,gblur=sigma=7[shade];[0:v][shade]overlay=${x}:${y}+5:format=rgb[base];[base][a]overlay=${x}:${y}:format=rgb,format=rgb24"
    ffmpeg -v error -y -i "raw/$shot.png" -i $logo -filter_complex $graph "Upload/$file.png"
    if($LASTEXITCODE){throw $shot}
}
Export-Capsule Header Header_Capsule_920x430 358 20 225
Export-Capsule Main Main_Capsule_1232x706 502 23 413
Export-Capsule Small Small_Capsule_462x174 242 9 24
Export-Capsule Vertical Vertical_Capsule_748x896 475 136 643
Export-Capsule Library Library_Capsule_600x900 436 82 669
Copy-Item Upload/Header_Capsule_920x430.png Upload/Library_Header_920x430.png
Copy-Item ../../../Steam_Images/Clover/Library_Logo_1280x720.png Upload/Library_Logo.png
if(Test-Path raw/Hero.png){Copy-Item raw/Hero.png Upload/Library_Hero_3840x1240.png}
if(Test-Path raw/Icon.png){
Copy-Item raw/Icon.png Upload/Icon_Shortcut_512x512.png
ffmpeg -v error -y -i raw/Icon.png -vf scale=184:184:flags=lanczos -q:v 1 Upload/Icon_App_184x184.jpg
ffmpeg -v error -y -i raw/Icon.png -vf scale=256:256:flags=lanczos Upload/Icon_Shortcut_256x256.png
}
} finally {Pop-Location}



