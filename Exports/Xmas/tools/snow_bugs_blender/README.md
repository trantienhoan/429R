# Snowball bugs (2026-12-08)

Paints the Christmas snow bugs on the pumpkin bugs' own UVs (headless Blender, never saves the .blend):
packed-snow shells with blue grooves, lumps and sparkles, icicles under a rim, candy-cane legs, ice fangs,
coal eye sockets. The eyes keep their colours. Small, fat and boss bugs (the "_Green" look) stay green with a
little snow on top.

| Script | Blend file (read only) | Writes |
|---|---|---|
| snow_spider.py | Assets/Blender/Spider_Enemy_NEW.blend | Spider_Enemy_Pumpkin[_Green]_Color_Xmas / _Normal_Xmas |
| snow_roach.py | Assets/Blender/Cockroach_Enemy_NEW.blend | Cockroach_Enemy_Pumpkin[_Green]_Color_Xmas / _Normal_Xmas |
| snow_bee.py | Assets/Blender/Bee_Enemy_NEW.blend | Bee_Enemy_Pumpkin[_Green]_Color_Xmas / _Normal_Xmas |

Colours are at the top of snow_common.py. Run (PowerShell):

    $env:SNOW_APPLY = "1"
    & "G:\steam\steamapps\common\Blender\blender.exe" -b Assets\Blender\Spider_Enemy_NEW.blend --python Exports\Xmas\tools\snow_bugs_blender\snow_spider.py

Without SNOW_APPLY the pictures go into this folder (a test); with it they go into
Assets/Themes/Christmas/Textures/Bugs (old ones are backed up first). Then, on Halloween, run
Tools > 429 Game > Theme > Christmas Setup > 3 Snow Bugs (it sets the colour AND the normal map rows).

preview_bug.py renders a picture sheet: set BUG = spider / roach / bee.
The ghost look (not used in the game now) keeps the older ice-blue texture from ../snow_bugs.py.
