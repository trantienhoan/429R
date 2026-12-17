# New snow faces: prompt for GPT (2026-12-17)

User: "Create prompt for GPT to create a new set of faces also, I want them naughtier and funnier, cuter."

**DONE 2026-12-17:** the user brought the sheet back (`Faces_GPT_Sheet_2026-12-17.webp` here). It was cut into
Snow_Faces.png by `Exports/Xmas/tools/faces/cut_faces.py`. Cells 14 and 15 were added to the snowballs (10 faces now), and
menu 22 was re-run. See "NEW SNOW FACES" in NOTES_Next_Time.md.

Today's set: `Assets/Themes/Christmas/Textures/Faces/Snow_Faces.png` (2048 x 2048, a 4 x 4 grid of 512 px cells, drawn
by `Exports/Xmas/tools/faces/faces.py`; menu Theme > Christmas Setup > 22 Snowball Faces cuts the cells onto the
snowballs and the boxing snowman). The new sheet must keep the **same grid and the same cell order**, so it can replace
the old one cell for cell.

How to use: paste the MAIN PROMPT into ChatGPT (image generation). If a face comes out wrong, redo just that one with
the ONE FACE prompt below and tell Claude which cell it is. Bring the sheet back as a PNG; Claude cuts the background
out (or ask GPT for a transparent background), checks the grid, and puts it in.

---

## MAIN PROMPT (copy everything in the box)

```
Make one square sprite sheet, 2048 x 2048 pixels, of 16 cartoon FACES for snowman characters in a cute, cheeky
Christmas VR game.

LAYOUT (very important):
- Exactly 4 columns and 4 rows of equal square cells (512 x 512 each). Read the cells left to right, top to bottom:
  cell 0 is top-left, cell 3 top-right, cell 12 bottom-left, cell 15 bottom-right.
- One face per cell, centred in its cell, fitting inside the middle 70% of the cell. Nothing may touch or cross a
  cell's edge.
- NO grid lines, NO numbers, NO text, NO labels.
- Plain flat pure white background everywhere (#FFFFFF), or fully transparent.

STYLE (all 16 the same):
- ONLY the facial features: eyebrows, eyes, mouth, tongue, teeth, cheeks, little sweat drops / sparkles / hearts.
  Do NOT draw the head, no face outline, no circle, no snowball, no body, no hands, no nose, no carrot.
  The features float on the white, as if drawn on a snowball.
- Bold, clean sticker style: thick near-black outlines (#17161C, about 14 px), flat fills, no gradients, no shading,
  no shadows, no texture, front view only.
- Small palette only: near-black #17161C, white #FFFFFF, mouth inside dark red #4A0E16, tongue pink #E5506E,
  blush pink #FFB7C5, sweat-drop light blue #9FD3F5, sparkle/heart warm yellow #FFD34D.
- Big, readable shapes (they are seen from 2-3 metres away in VR): large eyes, chunky brows, simple mouths.
- Mood of the whole set: NAUGHTY (cheeky, mischievous, teasing), FUNNY (silly, exaggerated), and CUTE (big shiny
  eyes, round shapes, rosy cheeks). Family friendly: playful naughty, never rude or scary-gory.

THE 16 FACES, in cell order:
0. Cheeky smirk: one eyebrow raised high, half-closed sly eyes, a lopsided smirk with a tiny tongue tip poking out
   of the corner.
1. Nyah-nyah taunt: eyes squeezed into happy arcs, big tongue stuck all the way out, a tiny spit sparkle.
2. Gremlin grin: huge shiny eyes with star highlights, a wide toothy grin with one tooth missing, rosy cheeks.
3. Kissy pout: pouty puckered lips blowing a kiss, one eye winking with long lashes, a small heart next to the lips,
   blush.
4. Laughing too hard: eyes as >< squeezed shut, happy tears flying, mouth wide open laughing, tongue visible.
5. Bored side-eye: flat half-lidded eyes looking to the side, cheeks puffed, lips pushed to one side ("whatever").
6. Derp: googly eyes of different sizes looking different ways, buck teeth, tongue flopping out to one side.
7. Flirty wink: one eye winking, the other with a sparkle, a sly closed smile with a tongue tip, one raised brow.
8. Fighter (ready to box): angry slanted brows, determined focused eyes, gritted toothy grin, one sweat drop. Cute
   but tough.
9. Ouch (just got punched): one eye squeezed shut, the other wide open, mouth a wobbly zigzag, a tiny tear.
10. Exhausted: droopy heavy eyelids, tongue hanging out panting, two sweat drops.
11. Gone crazy: mismatched huge eyes with tiny pupils, a giant manic grin full of teeth with the tongue out.
12. Terrified: huge eyes with tiny shaking pupils, eyebrows up in worry, teeth chattering (a grid of teeth),
    sweat drops.
13. Dizzy: spiral eyes, a wobbly squiggle mouth with the tongue out.
14. Sleepy cutie: closed curved eyes, a small open mouth with a drool drop, a little snot bubble.
15. Mischief cat face: closed happy arc eyes, a ":3" cat mouth, little blush lines, a sparkle ("hehe, I did it").
```

---

## ONE FACE prompt (to redo a single cell)

```
One cartoon face only, centred on a 512 x 512 plain pure white background, fitting in the middle 70%. Only the
facial features (brows, eyes, mouth, tongue, cheeks), no head outline, no circle, no nose, no body, no text.
Bold sticker style: thick near-black outlines (#17161C, about 4 px at this size), flat fills, no gradients or
shadows, front view. Palette: #17161C, #FFFFFF, mouth inside #4A0E16, tongue #E5506E, blush #FFB7C5, sweat
#9FD3F5, sparkles #FFD34D. Cute, cheeky and funny, family friendly.
The face: <paste the line of the face from the list above>
```

---

## Where each cell goes in the game (for Claude)

- Cells 0-7: the snowballs' random faces (`SnowballCells` in `Assets/Scripts/Themes/Editor/ThemeSnowFacesMenu.cs`;
  one picked at random per spawn by `RandomFace`, never twice in a row).
- The boxing snowman, in `PumpkinBoxer.Face` order (Fight, Taunt, Hurt, Tired, Crazy, Scared, Dizzy): cells
  8, 1, 9, 10, 11, 12, 13 (`ManCells`). Taunt shares cell 1 with the snowballs.
- Cells 14 and 15 are NEW (the old sheet had them empty): to use them, add them to `SnowballCells` (then the
  snowballs pick from 10 faces) and re-run menu 22.
- Bringing it in: keep the old sheet (back it up), cut the white to alpha (the material is cut-out), keep 2048 x 2048
  and the cell grid, then re-run Theme > Christmas Setup > 22 Snowball Faces on the Halloween theme and switch back to
  Christmas (the project rule for Setup menus). Check each cell's face sits in the middle 70% (the menu maps a fixed
  brows-to-chin share, `FeatureShare` 0.62, onto the coal face's old spot).
