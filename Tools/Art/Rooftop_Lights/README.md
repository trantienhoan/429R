# Rooftop candle and lantern

From the sheet `plan/art/429-Whack-and-Rooftop.png`, made 2026-12-29 by script.

- `model.py` makes the candle, the post, the clover lantern (Christmas) and the pumpkin lantern (Halloween), and writes `Rooftop_Lights.blend` and `Assets/Models/Rooftop/Lights/Rooftop_Lights.fbx`.
- In Unity: Tools > 429 Game > Theme > Rooftop Lights: New Look, or Old Look to go back. `old_looks.json` holds the old look. **Keep it.**
- Lights, flames, places and colliders are the old ones.
- Since 2026-12-30 the lantern falls when its post breaks: PlayMaker action Let It Fall in the post's Health FSM, state Activate Parts. Menu: Rooftop Lights: Lantern Falls With Its Post, or Lantern Stays In The Air.
- The bomb on the same sheet belongs to Whack-a-Snowman: Christmas Setup 27 (`ThemeWhackChristmasMenu.cs`).
