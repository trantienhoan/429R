# Environment kits: checkpoints

One entry per kit, as 429-Kit-Guide.md asks. Nothing here changes gameplay, places, UVs, colliders or the scene.

## 1. Rooftop, "Clover Citadel" (2026-12-25)

**Turn on / off:** Tools > 429 Game > Theme > Christmas Setup > 36 New Rooftop Stone / 36 New Rooftop Stone Off.
Run 36 again after "5 Rooms" or "Rooftop Gate Snow" (both write the old stone back).

**The guide assumed the kit rooftop is in the game. It isn't:** the scene makes `Rooftop_Base_Z` (since 2026-12-04).
Both rooftops got the same stone. The scene was not switched.

**Edited**
- Materials: Rooftop_Wall, Rooftop_Cursed, Rooftop_Pit_Cursed, Rooftop_Kit_Wall, Rooftop_Kit_Floor, Rooftop_Kit_Plaza,
  Rooftop_Gate_Snow_Mat_Xmas, Rooftop_Kit_Wall_Snow_Mat_Xmas (pictures only).
- New materials: Rooftop_Gate_Iron, Rooftop_Gate_Pumpkin, and a snowy Christmas version of each.
- Prefabs: Rooftop_Base_Kit (43 walls get snow at Christmas), both rooftops (8 gate parts each: bars and stone pumpkins).
- Theme: 52 new rows in Christmas Theme.asset, 16 gate rows changed.
- New pictures: Assets/M_Textures/Rooftop_Stone/, Assets/Themes/Christmas/Textures/Rooftop/ (Rooftop_Stone_Wall_Xmas,
  Rooftop_Kit_Snow_Floor_Xmas). Painted by Scripts/kits/paint_rooftop.py -> Unity/Rooftop/.

**Also changes, because it wears the same materials:** bowling roads, Boxing Gate floor and posts (snow at Christmas),
House_Round_Gate, House_Rooftop_Gate (an unused piece: its bars show stone lines), the broken floor and gate pieces.

**Kept:** the pumpkin-root seal (story) instead of the card's clover medallion; the clean snow floor; the kit's stone layout.

**Not built from the card:** clover shields on the walls, banner, green crystal.

**Gates (later the same day, after the user's GATE card):** menu 40 New Rooftop Gates / Off, on Rooftop_Base_Z only: stone gate with
towers, clover shield, lanterns and a metal part with gold studs. Minions break only the metal part. Scripts/gate_new/.

**Checked (Editor):** on, off, twice, both themes, round trip: every file as expected. Renderers, slots, triangles, colliders
and components the same. PC memory of the first ten pictures 55 -> 23 MB.
**Pending:** headset look, Quest frame time, a played round on the bowling roads and in the Boxing Gate.

Screenshots: Previews/Unity_Rooftop_Stone.jpg, Previews/Unity_Rooftop_Other_Places.jpg

## 2. Bedroom, "Storage & Bedroom" (2026-12-25)

**Turn on / off:** Tools > 429 Game > Theme > Christmas Setup > 37 New Bedroom Walls / 37 New Bedroom Walls Off.
Run 37 again after Build Bedroom Kit Room, Run Kit Wallpaper On or "5 Rooms" (they write the old paper or wood back).

**The guide fits here:** the scene makes `Bedroom_Kit_Base` (storage room, bedroom and the secret room behind it).

**The look**
- Storage room: pale parchment. Bedroom and secret room: night blue with gold clovers. Both colours are painted greyer or
  warmer than the card, because the rooms' shade is purple; in the game they come out like the card.
- Warm timber: boards on the floor and the ceiling, plain posts, frames and rims, darker boards on the doors.
- Christmas adds a line of snow at the foot of the walls and snowflakes between the clovers. The snow floor stays.

**Edited**
- Prefab: Bedroom_Kit_Base (which material 92 slots wear, Room Kit's list of wallpapers, the pieces three doors drop).
- Theme: 6 new rows in Christmas Theme.asset; the 18 snow floor rows go back to the new boards.
- New materials: Storage_Wall, Bedroom_Wall_Night, Bedroom_Planks, Bedroom_Timber, Bedroom_Door.
- New prefabs: Bedroom_Door_Break_Drop and Bedroom_Door_Break_Drop_No_Chain (variants of the shared pieces, new wood).
- New pictures: Assets/M_Textures/Bedroom_Kit/, Assets/Themes/Christmas/Textures/Rooms/ (Storage_Wall_Xmas,
  Bedroom_Wall_Night_Xmas). Painted by Scripts/kits/paint_bedroom.py -> Unity/Bedroom/.

**Kept:** the old wallpaper and Wood_Floor_Mat 1 untouched (the living room, benches, tables and barrels wear that wood);
Bedroom_Metal_Mat (70 prefabs); all UVs; 6 m of wall = u 1 (the new pictures are 3 m, tiled twice, and run on across joints);
the walls without their wooden strip (2025-11-25: a skirting is painted there instead of the old wood panels).

**Not built from the card:** hanging lanterns, arched windows with frost, clover padlock, gold ring, the green quilt bed.

**Checked (Editor):** on, off, twice, both themes, round trip: every file as expected; renderers, slots, triangles, colliders
and components the same. Played through storage room, its fight, bedroom, secret room: only one room's walls stand at a time,
no step in the paper at the joints, the broken door drops the new pieces. PC memory: old paper (3 pictures) 6.7 MB, the seven
new ones 3.7 MB.
**Pending:** headset look, Quest frame time, breaking the doors by hand, how blocky the lamp's shadows look on the pale walls.

Screenshots: Previews/Unity_Bedroom_Before_After.jpg, Previews/Unity_Bedroom_Rooms.jpg

## 3. Living room, "Royal Salon & Playroom" (2026-12-25)

**Turn on / off:** Tools > 429 Game > Theme > Christmas Setup > 38 New Living Room Walls / 38 New Living Room Walls Off.
Run 38 again after Build Living Room Kit Room, Fit Playroom Arms or Run Kit Wallpaper On (they write the old paper back).

**The guide fits here:** the scene makes `Livingroom_Kit_Base` (living room, the playroom at 1.5 x, the secret room).

**The look**
- Green panels with gold frames and lilies, a gold rail, sunk panels below. Painted lighter and greener than the guide's
  #125357, because the rooms are dark and their shade is blue.
- The walls with a door have no gold frames where the door is, so no frame is cut in half.
- The four walls that break (the playroom's arms) show bricks under torn plaster, and break into the same bricks.
- Cream ceiling with gold lines, parquet floor, brass lamp. Doors and frames wear the bedroom's new timber.
- Christmas adds a small snowflake above and below each lily and a line of snow at the foot of the walls. The snow floor
  stays.

**Edited**
- Prefab: Livingroom_Kit_Base (which material 53 slots wear, Room Kit's wallpaper, the pieces 8 things drop).
- Theme: 12 new rows in Christmas Theme.asset; the 22 snow floor rows go back to the parquet.
- New materials: Livingroom_Wall, _Wall_Door, _Wall_Door_Big, _Wall_Brick, _Ceiling, _Parquet, _Lamp.
- New prefabs: Livingroom_Brick_Wall_Drop, Livingroom_Ceiling_Drop (variants of the shared pieces). The doors drop the
  bedroom's Bedroom_Door_Break_Drop.
- New pictures: Assets/M_Textures/Livingroom_Kit/ (6), Assets/Themes/Christmas/Textures/Rooms/ (3 Livingroom_Wall*_Xmas).
  Painted by Scripts/kits/paint_living.py -> Unity/Livingroom/.
- Menu 37's helpers (picture, paint, pieces) are shared with 38; 37 tested again.

**Kept:** the old wallpaper, its Arm End twin, Brick_Spooky_Clean and Wood_Floor_Mat 1 untouched; all UVs; 3 m of wall = u 1;
the metal; the portals behind the brick walls; the pictures, puzzles, webs, lights, garlands and wreaths.

**All panels must stay alike:** in the playroom a wall's 31 cm end (always u 0-0.103) carries on in the arm's wall, in the
middle of a panel. A first try with a snowflake in every second panel gave half a lily and half a snowflake there.

**Not built from the card:** hanging lanterns, arched doors, gold door handles and horseshoe, the stone fireplace, red sofa and
rug, toy blocks and train. No stockings (user).

**Checked (Editor):** on, off, twice, both themes, round trip: every file as expected; renderers, slots, triangles, colliders
and components the same. Played through living room, its fight, the secret room and the playroom: one room's walls at a time, no
step in the paper; a door, a brick wall and the ceiling broken: the new pieces. PC memory: the old paper with its bump
pictures 11.3 MB, the nine new pictures 4.8 MB.
**Decided (user, 2026-12-25):** keep the bricks. The four playroom walls that break are meant to be seen.
**Pending:** headset look, Quest frame time.

Screenshots: Previews/Unity_Livingroom_Before_After.jpg, Previews/Unity_Livingroom_Rooms.jpg
