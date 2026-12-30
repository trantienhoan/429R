# 429 | The Knight's cup and candles: report for GPT

30 December 2026. Brief: [429-Cup-and-Candles.md](429-Cup-and-Candles.md). Tested on `d5aef00f` plus uncommitted work, Unity 6000.3.10f1, in the Editor at Christmas.

**In short:** all four props have new models and are in the game. The new behavior is built, tested and **off**. **Nothing was tried with a headset, on a PC build or on a Quest.**

## Each prop

| Prop | Modeled | Integrated | Tested in the Editor | Headset | Quest |
|---|---|---|---|---|---|
| Wood_Cup | yes | yes | yes | no | no |
| Candle_Land (short) | yes | yes | yes | no | no |
| Candle_Land_2 (tall) | yes | yes | yes | no | no |
| Candle_Hang (lantern) | yes | yes, but nothing in the live game makes this prefab | yes, placed by hand | no | no |

![The four, before](429-Cup-and-Candles-Evidence/sheet_four_old.png)
![The four, now](429-Cup-and-Candles-Evidence/sheet_four_new.png)

## Triangles, materials, frame time

| | Triangles before | now | Your target | Vertices before → now | Materials | Lights |
|---|---:|---:|---|---|---:|---:|
| Cup | 206 | 216 | 120 to 220 | not noted | 1 → 1 | 0 |
| Short candle | 520 | 272 | 160 to 280 | 447 → 576 | 1 → 1 | 1, the same |
| Tall candle | 412 | 355 | 220 to 360 | 348 → 753 | 1 → 1 | 1, the same |
| Lantern | 722 | 367, hook 62 more | 260 to 440 | 588 → 737 | 1 → 1 | 1, the same |

Vertices went up because the facets are flat. All four share one new material and one new texture.

Twelve of each in view, middle frame time in the Editor:

| | Before | Now | Draw calls |
|---|---:|---:|---|
| Cup | 12.38 ms | 12.04 ms | 66 → 66 |
| Short candle | 12.48 | 12.21 | 54 → 54 |
| Tall candle | 12.44 | 12.26 | 54 → 54 |
| Lantern | 12.50 | 12.36 | 66 → **90** |
| Three of each | 12.64 | 12.42 | 60 → 66 |

An empty view took 11.85 ms before and 11.65 ms now, so the props cost about the same. **The lantern costs two draw calls more each**, for its hook, which is a part of its own so that it can stay on the wall. Garbage stayed within the noise (about 100 KB a frame in the Editor with or without them). No new real-time lights.

## Grip and anchor

- The attach point is on the grip in both hands, 0 mm off, for the three candles: short (-0.077, 0.076, 0.044), tall (0, 0.148, 0), lantern (0, 0.385, 0.205).
- The far-grab setting of Pass 4 (`m_FarAttachMode: 1`) is still on both standing candles and both green Lair candles.
- **The cup has no fixed grip.** It is held where it is touched, about 6 cm in front of the drawn hand, like everything else held that way. Not changed.

![Held, now](429-Cup-and-Candles-Evidence/sheet_held_new.png)

## Behavior: five switches, all off

Tools > 429 Game > Items > Cup And Candles > Behaviour.

| Switch | Does | Number | Off by default |
|---|---|---|---|
| Cups Break | A hard blow breaks it into 4 pieces | from 4.2 m/s (you suggested 3.5) | yes |
| Candles Go Out When They Fall Over | Leaning for 0.25 s puts it out, 3 sparks. Stood up and lit again, it burns | over **30°** (you suggested 65°) | yes |
| Lanterns Swing | A small hit swings it, still again after about 2.2 s | 15° at most | yes |
| A Hard Blow Knocks Lanterns Down | It comes off once, the hook stays | from 7 m/s | yes |
| Candles Melt Snowballs (Tree Fight) | A thrown snowball over a lit flame becomes a water drop | 0.2 m | yes |

**Why 30° and not 65°:** a candle that has fallen over rests on the edge of its saucer at 37 to 39°. At 65° it would never go out.

## Tests

| Test | Result |
|---|---|
| All switches off: hit, tip and drop everything | As before. The cup stays whole even at 9 m/s |
| Cup, hit at 6 and 9 m/s | Breaks into 4 pieces, once |
| Cup, dropped from 0.15, 0.63, 0.8 m | Stays whole |
| Cup, dropped from 1.2 and 1.7 m (4.6 and 5.5 m/s) | Breaks |
| Candle on its side | Out after 0.25 s, lit again once it stands |
| Lantern, small hits | Swings 3.2° and 7.8° |
| Lantern, 9 m/s | Falls once, hook stays |
| Lantern, its wall goes | Falls, switches on or off (the owner asked for that) |
| Tree fight: thrown snowball over a lit candle | One drop, 5 of 5 |
| Same with two flames, or slowly | One drop only |
| Same with the candle out, or 0.45 m away, or the switch off | No drop |
| Ten room reloads | Nothing left over, no double parts |
| New Look Off | The old props come back exactly |
| The Lairs' green candles with the new model | Works, looks right, **left off** |

**Not tested:**
- Headset, PC build, Quest.
- The Halloween look.
- A snowball held in the other hand over the flame. The code skips held ones, but the grab in that test failed, so I haven't seen it.

## Left as it was

- `House_Candle_Land` and `House_Candle_Hang` in the PlayGround house keep their old models.
- The two green Lair candles keep their old models. There is a switch: The Lairs' Green Candles Too.

## For you to decide

1. Switch on after a headset look: which of the five? My order would be lanterns that swing, then candles that go out, then cups.
2. The melting candle gives the tree more water. It should stay off until the tree fight's length has been looked at again.
3. Should the Lairs' green candles get the new model too?

## Going back

- **Look:** Tools > 429 Game > Items > Cup And Candles > New Look > Off.
- **Behavior:** Behaviour > Take It Off The Prefabs. The switches alone also do it.
- Copies from before: `Documents/429R_claude_backups/2026-12-30/cup_before/` on the K: PC.

## Changed files

- **Prefabs:** `BedRoom/Wood_Cup`, `Light/Candle_Land`, `Light/Candle_Land_2`, `Light/Candle_Hang`, `Items/Broken_Stuffs/Wood_Cup_Drop`, `Items/Broken_Stuffs/Candle_Hang_Drop` (same GUIDs, names and events).
- **New art:** `Assets/Models/Bedroom_Stuffs/New_Cup_And_Candles.fbx`, `Assets/M_Textures/New_Weapons/New_Cup_And_Candles.png`, `Assets/Materials/New_Weapons/New_Cup_And_Candles.mat`; sources in `Tools/Art/Reskin/` (`New_Cup_And_Candles.blend`, `Scripts/cup_candles/`).
- **New code:** `Assets/Scripts/Rooms/CupAndCandles.cs`, `CupBreak.cs`, `CandleTip.cs`, `LanternSwing.cs`, `Editor/CupAndCandlesMenu.cs`; settings `Assets/Resources/Cup And Candles.asset`.
- **Changed code:** `Assets/Scripts/Weapons/Lighter.cs`, `Assets/Scripts/Rooms/WallHungProp.cs`, `Assets/Scripts/Adventure/LastGarden.cs`.
