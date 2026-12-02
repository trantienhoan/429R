# Gate 2 (Slime Bowling): "make it better" prompts for Gemini (2026-12-02)

Round 3. `concept_v1.png` was the plan; the kit was built from it; then the lanes got wider (3.5 m), the pins bigger
(1.5x) and the purple portal mist was taken out of the arch. This round asks Gemini to paint our REAL game better,
so every picture stays something we can build.

## What's in this folder

| File | What it is |
|---|---|
| `concept_v1.png` | the approved look (the style target) |
| `Bowling_now_v3_sheet.jpg` | concept_v1 next to 10 pictures of the game today |
| `Bowling_kit_now_sheet.jpg` | all 28 kit and game pieces, sizes in metres |
| `screenshots_v3/01..10_*.jpg` | the 10 game pictures full size (1920 x 1080) to paint over |

## What we measured (game today vs concept_v1)

- **Too dark:** concept_v1 is 30% bright. The game is 6% to 20%. From the concept's camera it is 8%, and 6% with the
  game's fog, which turns the whole arena into one purple shape (picture 02).
- **Cold, not warm:** concept_v1 is warm (more red than blue, orange moon and horizon). The game is blue-navy, and no
  moon can be seen.
- **Pumpkins read dark brown:** the arch pumpkins and the giant finale pumpkin are orange in daylight (kit sheet) but dark
  brown in the night scene (pictures 06, 09, 10).
- **Lanes are grey-brown,** not honey wood. The gold arrows are small specks.
- **The island is a flat green square** with a brown dirt square, not a mossy round patch full of pumpkins.
- **The deck is a flat grey slab** with a thin ring line, not a chunky round stage. The braziers are thin poles with a
  cone flame.
- The slime pins and slimes ARE green in the game (the red on the kit sheet is the prefab's default colour).

## How to use

1. Open a new Gemini chat (an image model that can edit pictures).
2. Start with **Prompt 0**. Attach `concept_v1.png` and `Bowling_now_v3_sheet.jpg`. You get a written list of changes.
3. For each picture prompt, attach `concept_v1.png` first and then the ONE game picture named in the prompt. If
   Gemini gets confused, try one picture per new chat.
4. Save the ones you like here as `concept_v3_<name>.png` (for example `concept_v3_eye.png`), then tell Claude which
   ones to build.

---

## The rules (they are already inside every prompt; here so you can read them)

- Keep the layout: four straight lanes in an X, 90 degrees apart. Each lane is 3.5 m wide and about 20 m long, flat
  and level with the island. The island in the middle is about 5 m across.
- The pin deck at the end of each lane: a round stone stage about 4.7 m wide, cut STRAIGHT at the back, where the lane
  ends. Balls roll off that straight edge into the sky and break. No portal, no mist curtain, no wall there.
- Behind each deck (never over the lane): the pumpkin arch, about 5 m tall and 5 m wide in the game (the kit piece is
  3.6 m, scaled 1.5x), open in the middle (sky shows through).
- Six slime pins in a triangle, about 0.6 to 1 m tall, green. Two fire braziers, one on each side of the deck.
- Open sky above the lanes. Supports only from below (trestles, chains, small floating rocks).
- It must run on a Quest headset: chunky low-poly shapes, flat colours and soft gradients from one shared palette
  texture, glowing parts as simple emissive colours. No thin wires, leaves, fur or fine noisy detail.
- No text, no logos, no UI.

---

## Prompt 0: what to change (a written answer)

Attach: `concept_v1.png`, then `Bowling_now_v3_sheet.jpg`.

```text
Picture 1 is the approved concept art for a level in my VR game (Quest headset). Picture 2 shows the level as it is in
the game today: the top-left tile is the concept, the other 10 tiles are real screenshots.

The game version looks much darker, colder and flatter than the concept. Measured: the concept is 30% bright and warm;
the game is 6% to 20% bright and blue, and its fog turns the view from above into one purple shape. The pumpkins read
dark brown at night, the lanes look grey-brown, the island is a flat green square, the pin deck is a flat grey slab.

Some changes are on purpose and must stay: the lanes are now 3.5 m wide (wider than the concept), the slime pins are
bigger, and there is no purple portal at the end of the lanes: the deck is cut straight at the back and balls roll off
into the sky. Lanes about 20 m long, island about 5 m.

Give me the 12 changes that would make the game look most like the concept, most important first. For each one say:
which piece (use the names on the kit pieces: Island, Lane_4m, Lane_End, Rail_4m, Lane_Arrows, Deck, Rune_Ring,
Pumpkin_Arch, Brazier, Flame, Trestle, Chain_Rock, Floating_Rock, Cloud_Puff, Lantern, Lantern_Post, Pumpkin_Small,
Vine, sky, fog, lights), what to change (shape, colour as a hex code, glow, size, number of props), and why.
Keep every change buildable: low-poly shapes, flat colours from one palette texture, simple emissive glow, few lights.
Separate the list into: 1) lighting, sky and fog, 2) colours, 3) shapes and props. Short sentences, no code.
```

## Prompt 1: the whole arena from above, fixed (key art)

Attach: `concept_v1.png`, then `screenshots_v3/01_concept_angle_fogoff.jpg`.

```text
Picture 1 is the approved concept art of my VR game level. Picture 2 is the same level in the game today, from the same
camera. Repaint picture 2 in the style, palette and lighting of picture 1.

Keep from picture 2 (the game needs it): the camera, the four straight lanes in an X and their width (3.5 m, wider than
in picture 1), where every piece stands, the small island in the middle, the round stone pin decks cut straight at the
back with the pumpkin arch behind them and NO purple mist in the arch (open sky through it).

Take from picture 1: the brightness and warm glow, the big orange harvest moon and orange horizon, honey-coloured wood
lanes with gold inlays, candy-striped rails, a round mossy island full of little pumpkins, chunky stone decks with
glowing rune rings and fire braziers, bright orange jack-o'-lantern arches, soft purple clouds below, floating rocks
with lanterns.

Style: stylised low-poly game art for a Quest headset, chunky bevelled shapes, flat colours with soft painted
gradients, soft contact shadows, warm light pools against cool moonlight. No text, no logos, no UI.
```

## Prompt 2: what the player sees (eye level)

Attach: `concept_v1.png`, then `screenshots_v3/03_eye_down_lane.jpg`.

```text
Picture 1 is the approved concept art of my VR game level. Picture 2 is a real screenshot from the player's eyes
(1.6 m, standing on the island, looking down one lane at its pin deck 20 m away).

Repaint picture 2 so it looks as good as picture 1. Keep the camera, the lane's width (3.5 m) and length, and the
pumpkin arch at the far end with NO mist inside it (sky shows through). Make it brighter and warmer: honey wood with gold
arrow inlays, candy-striped rails, a glowing rune ring and a triangle of six green slime bowling pins with goofy faces on
the deck, a fire brazier on each side, bright orange glowing jack-o'-lanterns in the arch, a big orange moon low in
the sky, floating rocks with lanterns, soft purple clouds far below.

Readable in VR: the pins and the deck must pop out against the sky from 20 m away.
Stylised low-poly, chunky bevelled shapes, flat colours with soft gradients, no fine noise. No text, no UI.
```

## Prompt 3: the island

Attach: `concept_v1.png`, then `screenshots_v3/05_island_close.jpg`.

```text
Picture 1 is the approved concept art of my VR game level. Picture 2 is a real screenshot of the small island in the
middle (about 5 m across) where the player stands and grabs pumpkin bowling balls.

Redesign the island in the style of picture 1, from the same camera. Keep: the four wide lanes starting at its edges,
four arrow stones where you bowl from, ball vines that hold pumpkins at hand height (0.8 m), two lantern posts, a flat
open area in the middle to stand and fight on (no props there). Make it a cosy mossy patch: soft round edges, a
scalloped grass rim, little pumpkins and candles round the border, a dirt patch with a pumpkin patch feel, roots and a
rocky underside. Warm lantern light pools on the grass.

Stylised low-poly for a Quest headset, chunky shapes, flat colours with soft gradients, no tiny grass blades or leaves.
No text, no UI.
```

## Prompt 4: the pin deck and the pumpkin arch

Attach: `concept_v1.png`, then `screenshots_v3/06_deck_close.jpg`.

```text
Picture 1 is the approved concept art of my VR game level. Picture 2 is a real screenshot of the pin deck at the end of
a bowling lane: six green slime pins in a triangle on a stone stage, a rune ring, two fire braziers, and a pumpkin arch
behind it.

Redesign the deck, the braziers and the arch in the style of picture 1, from the same camera. Keep: the deck as a round
stone stage about 4.7 m wide, cut STRAIGHT at the back where the lane ends (balls fall off there, so no wall, no
portal, no mist), the 3.5 m lane in front, the arch BEHIND the deck (not over the pins), open in the middle so the sky
shows through. Make the stone chunky and warm (plum-grey with a thick rim and a carved trim), the rune ring glow
softly, the braziers sturdy iron bowls on stone feet with big fire, the arch made of bright orange glowing
jack-o'-lanterns, readable at night.

Stylised low-poly for a Quest headset, chunky bevelled shapes, flat colours with soft gradients. No text, no UI.
```

## Prompt 5: the finale (the giant pumpkin)

Attach: `concept_v1.png`, then `screenshots_v3/10_finale_pumpkin_rolling.jpg`.

```text
Picture 1 is the approved concept art of my VR game level. Picture 2 is a real screenshot of the finale: a giant
jack-o'-lantern boss (about 2 m) rolling down a wide bowling lane at the player.

Repaint picture 2 in the style of picture 1, same camera and lane. Make the boss read at night: bright orange skin,
a fiery glow inside its carved face, a little motion trail and dust from the wood, scary but fun. Bright warm moonlit
sky, the pin deck behind it glowing.

Stylised low-poly for a Quest headset, chunky shapes, flat colours with soft gradients. No text, no UI.
```

## Prompt 6: the kit sheet, improved

Attach: `concept_v1.png`, then `Bowling_kit_now_sheet.jpg`.

```text
Picture 1 is the approved concept art of my VR game level. Picture 2 is the kit sheet of the pieces we built for it (the
names and sizes in metres are on each tile; ignore the red colour on the pins and slimes, they are green in the game).

Make a new kit sheet with the SAME pieces at the SAME sizes, each one improved to match picture 1: Island, Lane_4m,
Lane_End, Rail_4m, Lane_Arrows, Approach_Stone, Deck (cut straight at the back), Rune_Ring, Pumpkin_Arch (no mist, open
middle), Brazier, Flame, Trestle, Chain_Rock, Floating_Rock, Cloud_Puff, Lantern, Lantern_Post, Pumpkin_Small, Vine,
the giant boss pumpkin, the pumpkin bowling ball, the green slime pin.

Every piece at three-quarter view on a plain dark grey background, space around it, same light for all. Chunky
bevelled low-poly shapes under 2,000 triangles each, flat colours and soft gradients from one shared palette, glowing
parts in simple emissive colours. No text, no labels.
```

---

## Tips

- **It changed the layout** (narrow lanes, mist in the arch, a portal, lanes bending): "keep picture 2's layout
  exactly; only change colours, light and the look of each piece".
- **Still too dark:** "brighter, readable, more moonlight, warm glow on the wood".
- **Too busy:** "fewer, bigger props; keep the lanes and the middle of the island clear".
- **Too real or too detailed:** "simpler, chunky toy shapes, flat colours, like a polished indie VR game".
- **It added text:** "no text anywhere".
- Gemini cannot see sizes: if something grows too big or small, name it in metres again ("pins up to the knee").
- Earlier rounds: `PROMPTS.md` (11-18), `PROMPTS_v2.md` (11-22, made concept_v1).
