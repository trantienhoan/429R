429 | Cloud Sea • Unity 6000.3 / URP
Based on the public 429R main branch. Prototype, untested in Unity.

1. Start with saved, backed-up kit prefabs. Close Prefab Mode and exit Play Mode.
2. Merge the included Assets folder into the project root. Keep the folder name.
3. Run Tools > 429 Game > Rooms > Cloud Sea > Install or refresh.
   This saves Bedroom_Kit_Base and Livingroom_Kit_Base in place. It adds one
   child under Floor Edge Fade. Rerun after rebuilding the kits or edge fade.
4. In Play Mode lower the walls, look past the floor and spawn an Enemy.
   Test both kits, the scaled playroom, secret floor, both themes and resets.
   Check each eye and verify floor boundaries, teleport and visibility below.
   The sheet is opaque. Content below it will be hidden from above.
5. Compare CPU and GPU frame times in headset in the same open room with
   the component's renderer active vs the whole Cloud Sea child turned off.
   Check GC.Alloc, overdraw and frame spikes with several enemies present.
   No performance numbers have been measured.

The sheet follows the existing edge renderer. Closed walls hide it.
No changes to the walkable floor, rooftop, gates, skybox or lighting.
The mesh is flat with baked cloud shading. No automatic scrolling.
Tune colors and repeat distance in Assets/CloudSea429/Sea.mat.
The default detection uses active Enemy tags within 25 world metres of the
kit origin at 4 Hz. It can include idle enemies, parts or corpses and miss
untagged or distant bosses. For exact encounter timing call SetCombat(true)
from your encounter start and SetCombat(false) on clear/reset on the
active CloudSea429 component. This takes over until automatic is re-enabled.
To preview manually, disable Automatic and toggle Fighting in Play Mode.

Rollback: Run Tools > 429 Game > Rooms > Cloud Sea > Remove from kits
before removing Assets/CloudSea429 in Unity. Review both prefab diffs.
