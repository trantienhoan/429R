# 429 | Showdown

Open Steam_Images/Showdown/Steam_Art_Showdown.blend for the editable main shot. Textures are packed. The gold clover logo is a transparent textured plane parented to the camera. Toggle its render visibility for a clean plate. The Upload folder uses the original PNG composited after rendering to preserve color across sizes. F12 uses Blender color management, so the logo may vary slightly.

The scene is based on Steam_Art_xmas.blend and the Encore pose. It refreshes the Knight geometry from Assets/Blender/Knight_429.blend while retaining the Steam armature, eye material, lighting and sword animation pose. The Christmas cast comes from the Unity project FBX files. The boss uses the surprise tile, a lifted hat, a flying nose and a custom snowball arm pose. The insects use three face tiles. The Snow Fruit Tree uses its 16 game slots, the Snow_Ball model and painted palette. Castle_Barrel and Wrapped_01, 04 and 07 complete the foreground. This is a staged illustration. Unity scripts, animated Greenheart effects, shaders, collision and gameplay are outside this scene.

Rebuild from the project root in PowerShell with Blender 5.3.1 and FFmpeg. Back up any manual changes to Showdown first. The promo step writes the editable scene and HD image into Steam_Images/Showdown. The export scripts produce Upload and Showdown.png under Exports/Steam_Art/Showdown. The master Blender file opens on the main camera. Other aspect ratios use their own scripted staging.

    $b='E:/Steam/steamapps/common/Blender/blender.exe'
    $d='Exports/Steam_Art/Showdown'
    & $b --factory-startup -b Exports/Steam_Art/Steam_Art_xmas.blend -t 6 --python-exit-code 1 -P $d/render.py -- all final
    & $b --factory-startup -b $d/Steam_Art_Showdown.blend -t 5 --python-exit-code 1 -P $d/promo.py
    & ./$d/Export.ps1
    & ./$d/Proof.ps1

