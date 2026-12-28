# 429 | Frost

Open Frost.blend in this folder for the editable header shot. It uses project textures, so keep it in the repo. F12 renders the clean image. The 429 logo is a separate overlay. The Knight and winter enemies come from the posed Steam_Art_xmas.blend snapshot. Live Unity prefab changes do not propagate into this scene.

From Exports/Steam_Art in PowerShell, rebuild using the original scene, v6 camera helpers and Blender 5.3.1. This regenerates Frost.blend, so save manual changes under another name first.

    & "E:/Steam/steamapps/common/Blender/blender.exe" --factory-startup -b Steam_Art_xmas.blend -t 6 --python-exit-code 1 -P Frost/render.py -- all final
    & ./Frost/Export.ps1

Replace all with Header, Main, Vertical, Small, Library, Hero or Icon to render selected shots. Omit final for low-sample previews. The script moves the boss and moon for different compositions. Export.ps1 uses ffmpeg and the existing Christmas 429 logo. Upload contains public assets only. The store and library headers share artwork.
