# New jigsaw puzzle pictures (ChatGPT) — 2026-12-03

User: "check image for puzzle mini game, the jigsaw one, create prompt for chat GPT to create 4 new images for us, 2 big
and 2 small. Then make them be random when in the game. Check the content on them pictures also to fit with the game."

## What we have today (`PUZZLE_pictures_now.jpg`)

| Frame | Painting size | Pieces | In the scene | Fits the game? |
|---|---|---|---|---|
| Picture_Hang_1_Broken | 0.57 x 0.58 m (square) | 9 | no | YES: cartoon pumpkin smashed by a hammer |
| Picture_Hang_2_Broken | 0.46 x 0.47 m (square) | 9 | no | YES: cartoon pumpkin hit by a bat |
| Picture_Hang_3_Broken | 0.46 x 0.47 m (square) | 9 | YES (Picture_Hang3_Pos_2) | YES: cartoon pumpkin squashed by a slipper |
| Picture_Hang_4_Broken | 0.95 x 0.97 m | 9 | YES (Picture_4_Pos x2, Picture_Hang3_Pos_2) | YES: the story's lair portrait. Stays as it is (not random) |
| Picture_Hang_5/6/7_Broken | 0.54 x 0.64 m | 9 | no | NO: realistic oil-painted pumpkins with human-like faces (5 is a real grumpy man's face) |
| Picture_Hang_8_Broken | 2.75 x 1.55 m (16:9) | 28 (7 x 4) | YES (Picture_Hang_Pos x2) | NO: dark realistic painting, a wolf (no wolves in the game) |

All of today's paintings are cut from the furniture atlas: the small ones are only 194-309 pixels wide, the big one
1217 x 684 (blurry for a puzzle you look at from 1 m). The new ones will be 1024 (small) and 1536 (big).

## What the game will do with them

- Every broken picture except the lair portrait (4) picks its picture at random each time it appears: 8 from the
  2 big ones, 1-3 and 5-7 from the 2 small ones. 1-3 also keep their own cartoon painting as a choice (Keep Own
  Painting on); 5-8 don't (their own paintings don't fit). Two pictures in play never show the same one if there's
  another to pick.
- A picture of another shape shows its middle: frame 8 is 16:9, so a 3:2 picture loses a strip at the top and bottom;
  frames 5-7 are a bit taller than wide, so a square picture loses a strip at each side.

## How to make them

1. Open a NEW ChatGPT (or Gemini) chat. Attach all 3: `Puzzle_style_reference.jpg` (this folder: our 3 cartoon puzzle
   paintings), `Exports/Bugs_Concept/Pumpkin_style_sheet.jpg` (the game's real pumpkins) and `Knight_reference.jpg`
   (this folder: OUR knight, front with sword, side with shield, from behind; from the Steam art renders). Without
   it they draw a knight of their own (user 2026-12-03: "gemini and gpt are adding their own knight, I want to use
   mine").
2. Paste prompt 1. Keep the one you like (ask it to try again if not), then paste 2, 3 and 4 in the SAME chat so the
   style stays the same.
3. Download each as **PNG** (not .webp). Put the big ones in `Exports/Puzzle_Pictures/Big/` and the small ones in
   `Exports/Puzzle_Pictures/Small/` (any file names).
4. In Unity: Tools > 429 Game > Rooms > Set Up Random Puzzle Pictures (or tell Claude "the puzzle pictures are in").

The style text is the same in all 4 prompts, so each one also works on its own. The same prompts work in Gemini.

```text
1 — BIG (wide 16:9): "The Pumpkin House"
Make a new picture in the exact style of the attached pictures: a warm, bright cartoon painting like a modern 3D
game's art, chunky soft shapes, flat colours with soft gradients and soft shading, bold and readable. Pumpkins look
exactly like the attached style sheet: bright matte orange with soft ribs, short curly olive-green stems, angular
yellow-glowing eyes with dark-brown rims, a small triangle nose and a zig-zag grin. Not realistic, not an oil
painting, no human faces.
The picture: a cut-away dollhouse view of a spooky house at night, its front wall gone so we see 4 rooms side by side
and a rooftop above them: a storage room full of boxes and shelves, a bedroom with a bed and a wardrobe, a living
room with a sofa and a lamp, a playroom with towers of wooden jenga blocks. In every room a small laughing
jack-o'-lantern wearing a hat hides behind the furniture, and little spiders and cockroaches that look part pumpkin
(orange pumpkin bodies, thin dark legs) crawl about. Old wooden treasure chests with a glowing green seed inside. On
the rooftop a big tree glows green under the moon, with 4 stone gates and wooden barrels. Warm lamp light in the
rooms, cool blue-purple moonlit night outside.
It will be cut into a 28-piece jigsaw (7 across, 4 down), so: fill the whole picture with detail, every part looks
different from the others (different colours and things), no big empty sky, wall or floor. No text, letters,
numbers, logos or signature, no frame or border: the picture goes right to the edges. Wide landscape 16:9; if you
can only do 3:2, keep the top and bottom 8% free of anything important (it gets cut off).
```

```text
2 — BIG (wide 16:9): "The Big Fight on the Rooftop"
Same style as before (the attached pictures: warm bright cartoon game art, chunky soft shapes, flat colours with
soft gradients; pumpkins exactly like the style sheet: bright matte orange, soft ribs, curly olive-green stems,
angular yellow-glowing eyes with dark-brown rims, triangle nose, zig-zag grin; not realistic, no human faces).
The picture: a night battle on a round stone rooftop. In the middle a giant evil jack-o'-lantern boss laughs with
his mouth wide open, holding a small glass jar with a tiny glowing green fairy girl inside. In front, seen from
behind (like the 3rd view of Knight_reference.jpg: the back of his big round green helmet with the two pointed
tips), our knight stands ready to fight, the green clover shield on one arm and the big green sword raised.
The knight is OUR knight from the attached Knight_reference.jpg, drawn in this picture's cartoon style, not a new one:
a small chibi knight with a very big round helmet and a small body; green armour with gold trim; the helmet has
two short pointed tips on top like cat ears and a wide gold-rimmed visor opening that shows a dark-brown face with
two big glowing light-green eyes; a light-green clover (shamrock) on the helmet; a green shield with a gold rim and
a big clover; a big bright-green sword with a gold crossguard; a brown belt with a gold buckle; dark-brown fists;
short green boots with gold bands. No silver armour, no feather or plume, no other knight.
Around them:
pumpkin-headed skeletons jumping out of wooden barrels, part-pumpkin spiders and cockroaches, purple torch flames,
wrapped candies flying through the air, colourful fireworks bursting in a deep blue night sky with a big moon.
It will be cut into a 28-piece jigsaw (7 across, 4 down), so: fill the whole picture with detail, every part looks
different from the others, no big empty sky or floor. No text, letters, numbers, logos or signature, no frame or
border. Wide landscape 16:9; if you can only do 3:2, keep the top and bottom 8% free of anything important.
```

```text
3 — SMALL (square 1:1): "Knight's Punch"
Same style as the attached puzzle paintings (they are a set: a cartoon pumpkin getting smashed by a hammer, a bat
and a slipper). Make the next one in the set, square: a cartoon jack-o'-lantern (exactly like the style sheet:
bright matte orange, curly olive-green stem, angular yellow-glowing eyes with dark-brown rims, triangle nose,
zig-zag grin) getting punched right in the face by OUR knight (attached Knight_reference.jpg) coming in from one
side: his dark-brown fist with the green and gold bracer hits the pumpkin, his big green helmet with the gold visor
and the two glowing light-green eyes leaning in behind it.
The knight is OUR knight from the attached Knight_reference.jpg, drawn in this picture's cartoon style, not a new one:
a small chibi knight with a very big round helmet and a small body; green armour with gold trim; the helmet has
two short pointed tips on top like cat ears and a wide gold-rimmed visor opening that shows a dark-brown face with
two big glowing light-green eyes; a light-green clover (shamrock) on the helmet; a green shield with a gold rim and
a big clover; a big bright-green sword with a gold crossguard; a brown belt with a gold buckle; dark-brown fists;
short green boots with gold bands. No silver armour, no feather or plume, no other knight.
The pumpkin's face squashes with a funny shocked look, orange pumpkin chunks, seeds and little stars burst out
all around, warm orange glowing background like the others.
It will be cut into a 9-piece jigsaw (3 x 3), so spread the detail over the whole square, each of the 9 parts
looks different. No text, letters, numbers, logos or signature, no frame or border. Square 1024 x 1024; keep the
left and right 8% free of anything important.
```

```text
4 — SMALL (square 1:1): "Set Her Free"
Same set and style (warm bright cartoon painting, flat colours with soft gradients, the style sheet's pumpkins).
Square: a tiny green fairy girl with glowing wings bursts free from a cracked glass jar, green light and sparkles
shooting out between the glass shards; behind her a grumpy jack-o'-lantern (style sheet face, eyes narrowed,
zig-zag grin turned into a frown) watches his prize get away, a broken padlock and a glowing green seed piece on
the wooden floor in front. Warm orange pumpkin glow on one side, cool green fairy light on the other.
It will be cut into a 9-piece jigsaw (3 x 3), so spread the detail over the whole square, each of the 9 parts
looks different. No text, letters, numbers, logos or signature, no frame or border. Square 1024 x 1024; keep the
left and right 8% free of anything important.
```

## Fix a picture that has the wrong knight

Liked a picture but it drew its own knight? In the same chat (or a new one), attach that picture AND
`Knight_reference.jpg`, then paste:

```text
Keep this picture exactly as it is: same layout, same colours, same everything. Change ONLY the knight: replace
him with OUR knight from the attached Knight_reference.jpg, in the same place, the same size and the same pose
(seen from behind if he was seen from behind, like the 3rd view of the reference), drawn in this picture's
cartoon style.
The knight is OUR knight from the attached Knight_reference.jpg, drawn in this picture's cartoon style, not a new one:
a small chibi knight with a very big round helmet and a small body; green armour with gold trim; the helmet has
two short pointed tips on top like cat ears and a wide gold-rimmed visor opening that shows a dark-brown face with
two big glowing light-green eyes; a light-green clover (shamrock) on the helmet; a green shield with a gold rim and
a big clover; a big bright-green sword with a gold crossguard; a brown belt with a gold buckle; dark-brown fists;
short green boots with gold bands. No silver armour, no feather or plume, no other knight.
```

## Files

- `PUZZLE_pictures_now.jpg`: the 8 puzzle paintings today, with sizes and where they're used.
- `Puzzle_style_reference.jpg`: paintings 1-3, the style to match (attach to ChatGPT).
- `Knight_reference.jpg`: OUR knight (Steam art renders: front with sword, side with shield, from behind); attach it
  so the AI draws him, not a knight of its own.
- `Random_mapping_test.jpg`: the random-picture check with a colour-coded test picture on every frame (corners and
  arrow right, pieces match the whole, the strips that should be cut are cut). The test picture is removed again.
- `Big/`, `Small/`: put the new PNGs here (the menu makes the game's copies in `Assets/M_Textures/Puzzle_Pictures`).
- Code: `Assets/Scripts/Rooms/RandomPuzzlePicture.cs`, `PuzzlePicturePool.cs`, menu `Rooms/Editor/PuzzlePicturesMenu.cs`,
  list `Assets/Data/Rooms/Puzzle Pictures.asset`.
