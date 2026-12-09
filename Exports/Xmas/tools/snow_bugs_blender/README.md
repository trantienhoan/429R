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

red_minibosses.py (plain Python with numpy + scipy, no Blender) makes the mini bosses' RED look from the green one:
<Bug>_Enemy_Pumpkin_Red_Color_Xmas / _Red_Normal_Xmas, with smooth snow caps. Without --apply it writes a test into the
job folder; with it into Assets/Themes/Christmas/Textures/Bugs. Then Christmas Setup > 16 Mini Boss Look.
Spider_Smol_3 (the third spider model) has its own UV layout, so every spider look also has a _V3 texture painted for
it alone (user 2026-12-09: the snow edge stepped on model 3). Paint both looks for it into the Bugs folder (PowerShell):

    $env:SNOW_ONLY = "Spider_Smol_3"; $env:SNOW_PREFIX = "Spider_Enemy_Pumpkin_V3"; $env:SNOW_OUT = "K:\Repository\429R\Assets\Themes\Christmas\Textures\Bugs"
    & "G:\steam\steamapps\common\Blender\blender.exe" -b Assets\Blender\Spider_Enemy_NEW.blend --python Exports\Xmas\tools\snow_bugs_blender\snow_spider.py

(clear the three variables afterwards). That writes Spider_Enemy_Pumpkin_V3[_Green]_Color/_Normal_Xmas; then
red_minibosses.py --apply makes Spider_Enemy_Pumpkin_Red_V3_* from the green one. Menus: Christmas Setup > 17 Spider
Model 3 Snow (white + green) and 16 Mini Boss Look (red) give model 3 its own materials.
