# 429 | Encore

The editable main shot is Encore.blend. Keep it in this folder to resolve the project textures. F12 produces the clean plate. The existing 429 logo is overlaid separately in Export.ps1. The original Frost set and game assets are untouched.

Rebuild in PowerShell from Exports/Steam_Art with the original Steam_Art_xmas.blend and the v6 helpers. Save manual changes to a separate file before rebuilding.

    & "E:/Steam/steamapps/common/Blender/blender.exe" --factory-startup -b Steam_Art_xmas.blend -t 6 --python-exit-code 1 -P Encore/render.py -- all final
    & ./Encore/Export.ps1

For test renders replace all final with Header Main Small Vertical Library Hero Icon or any selection of those names. Include final to create full resolution raw plates. Export.ps1 requires ffmpeg.

pose.py changes the armature, moves the existing sword sparks, adds a layered slash and modifies the snowman expression for this illustration only. Its vertex ranges are specific to the archived Christmas scene. Do not use on a different boss mesh. The portrait and landscape cameras stage the boss separately. Keep the actual gameplay screenshots separate from this promotional artwork.
