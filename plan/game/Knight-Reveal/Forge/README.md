# 429 | Knight and title study

Made in Blender 5.3.1. The two .blend files contain packed textures. Use a copy for further work. The Unity project assets are unchanged.

## Character

Open Knight-Clover.blend for the rigged character. The armature starts in Rest Position for inspection. The existing pose data is still present. Select Pose Position before posing. Sword and shield start hidden. The previous combined Knight.blend remains unmodified. This study uses the modular Pie_Knight from Assets/Blender/Knight_429.blend.

The original brown body retains its mesh, skin weights, UVs and original material. The helmet has taller tips and a raised brow emblem. Helmet, bracers, chest and boots use small bevels, flat shading and the new Knight-Enamel.png atlas. That atlas is for the armor material only. Do not overwrite the old shared diffuse or assign the new atlas to the brown body. The raised clover and bevels are render details. Review their skinning and triangle cost before any game export.

## Logo

Open 420-Reveal.blend in the Title animation scene. The editable armor rig is in the other scene. The title uses a separate snapshot of its helmet and brown head with custom smile curves and new curled fists. Changes to the character rig do not automatically propagate to the title.

- Frame 1 shows the full 420. The 4 and 2 come from the existing Steam lettering and keep their size throughout.
- Frames 10–26 show two bumps against the paper inside the zero.
- Frames 27–41 tear the seal, shed the ring and bring the Knight forward.
- Frame 49 is the final logo still. The head tilts gently near the end.
- The timeline is 84 frames at 24 fps. The video is a silent 960 × 540 review copy. The Blender scene is configured for 1920 × 1080 PNG sequence output.

01-420.png and 02-Knight.png include the forest background. The transparent exports omit the background and floating accent clovers. The dark paper inside the zero is intentional.

## Rebuild notes

The Blender files are usable directly. Running forge.py rebuilds them from project sources and overwrites the renders. Preserve manual edits first. Use Blender background mode with factory startup and the project checkout available. The optional bake argument after -- rebuilds the enamel texture. The script uses the original project logo profile and calls seal.py. Use verify.py to compare the source body to both saved files. Use alpha.py and preview.py with 420-Reveal.blend loaded for the cutouts and preview frame sequence respectively.
