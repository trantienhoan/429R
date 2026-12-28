# Snow Fruit Tree: what was made and what was checked (2026-12-25)

Brief: [plan/art/Pumpkin-Tree/Snow-Fruit](../../../plan/art/Pumpkin-Tree/Snow-Fruit/README.md). In the game through
`Tools > 429 Game > Theme > Christmas Setup > 44 Snow Fruit Tree` (and `... Off`). Halloween keeps the Everyday tree.
The user asked for a second, better model the same evening ("re-do the Tree, do your best"): that one is in the game now.

## Files
- **`Snow_Fruit_Tree_2.blend`: the tree that is in the game, and the one to edit.** Colours show at once, the skeleton is hidden
  (not locked: a locked one makes the export drop the growth without a word), and the 16 fruit spots are marked as a guide.
- `Snow_Fruit_Tree.blend`: the first model, given to the user to edit. It is the user's: never save over it. Not in the game any more.
- `Snow_Fruit_Tree_Pieces.blend`: the 18 broken pieces, each in its old piece's own place (`break.py`).
- `Snow_Fruit_Tree_Comparison.fbx`: the same export as the game's.
- `model.py` builds it from a copy of Growth-Reference.blend (`ref.blend`), and writes the two small colour pictures and
  `Snow_Fruit_Core.fbx` (the pale ball). `prepare_edit.py` makes the file to edit. The rest makes the pictures.
- `Pictures/`: next to the concept sheet, all sides, growth new over old, 4/5/6/9 pieces, breaking, and Unity.

## After an edit, back into the game
1. Work on a copy of the .blend. Export it with `Exports/Story/export_pumpkin_tree.py` to
   `Assets/Themes/Christmas/Models/Snow_Fruit_Tree/Snow_Fruit_Tree.fbx`.
2. Cut the 18 pieces again with `break.py` -> `Snow_Fruit_Tree_Drop.fbx`, same folder.
3. Run menu 44. Check growth, the 4/5/6/9-piece leaves and breaking in Play.

## Against the original
| | Old | New |
|---|---|---|
| Bones, bone order, bind poses, clip | 4 bones, Pumpkin_Tree_Grow | the same (0.000 % off in Unity) |
| Size at frame 420 | 5.98 x 6.37, -0.28 to 5.33 | 5.98 x 6.37, -0.29 to 5.33 |
| Leaf clumps in the model | 170 | 170 |
| Leaves for 4 / 5 / 6 / 9 seed pieces | 102 / 170 / 238 / 442 | the same |
| Triangles for 4 / 5 / 6 / 9 seed pieces | 5 pieces 4787, 9 pieces 8051 | 6006 / 7076 / 9772 / 15118 |
| Points in the mesh, 5 pieces | 6584 | 20558 (flat facets) |
| Materials | 2, leaves see-through | 2, all solid |
| Broken pieces | 18 | 18 |

The 12 big snowy cushions of the crown are each one leaf clump, and all of them are there from 4 pieces on: more seed pieces fill
the crown between them.

## Checked in the Editor (Play, rooftop, Christmas)
- Grows with the game's own timing (frame 420 after 14.0 s); all 16 fruit spots get fruit; stems end at the spots.
- 345 health as before; at 0 it breaks into its 18 pieces, which are gone after 5 s; the tree is gone.
- Frame time (main thread): 6.5 to 6.9 ms with 4, 5, 6 and 9 pieces; the old tree there was 6.7 ms.
- Off and on again: the Everyday tree is back exactly, then the prefab and the theme are the same byte for byte.
- The colliders, rigidbody, FSMs, light, mist and fruit spots were not changed.

## One choice of ours
In the game the big ball always cracks after 11 seconds, while the tree opens. That stays. The concept shows a pale ball in the
fork of the grown tree, lit green from below, so a smaller one (`Snow_Core`, only a look, no collider) is what is left. It shows
once the shell has burst (`Scripts/Story/CoreAfterShell.cs`).

## Greenheart (2026-12-27)
The stem and the eight snow-tipped leaves that hold the snowball are not in the .blend: `Scripts/Story/GreenheartShape.cs` makes
them in the game. Menu 44 puts it on, menu 45 switches it. See `docs/429-fangs-and-tree-progress.md`, part 3.

## Pending
- Headset: look from 3 m in a dark room, size and comfort under the crown.
- Quest: not measured (three times the mesh points of the old tree; share points between flat facets first if it is too much).
