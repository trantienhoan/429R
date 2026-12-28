# Greenheart | Christmas tree A/B test

**In the game since 2026-12-27** — [what is built and measured](../../../../../docs/429-fangs-and-tree-progress.md), [before and after](Greenheart-Before-After.mp4), [pictures](Greenheart-Before-After.jpg), [twigs before and after](Greenheart-Twigs.jpg). Headset test left. The game's own code is in `Assets/Scripts/Story`; the files here are the prototype.

**Current direction** — follow [Claude-Implementation.md](Claude-Implementation.md) through production integration. It supersedes the earlier test-only stopping point below.

Watch [429-Greenheart-Comparison.mp4](../../../../../429-Greenheart-Comparison.mp4). The right side adds a trail rising from the seed, six inward spiralling lights and eight snow-tipped leaves with gold veins. Watch at 4–10 seconds as the ball grows and around 11.4 seconds as the leaves unfold. The open leaves should frame the core like a flower.

This is an offline preview made with sampled poses from the game's growth clip, tree geometry and original textures. Both sides share camera, studio lighting and simulated shell timing. The preview floor does not hide geometry below the soil. The first seconds show underground parts. In-game lighting, particle effects, shell physics and break timing can differ.

## Claude Code integration

1. Keep Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab as the control. Create a temporary prefab variant for the Christmas test. Use the same planting event and room as the control, one tree at a time.
2. Import GreenheartShape.cs and GreenheartBloom.cs into the same assembly as Assets/Scripts/Story/ShellGrows.cs. Import GreenheartVertex.shader and create one shared material using 429/Greenheart Facets.
3. On Snow_Core beside ShellGrows and CoreAfterShell, add GreenheartBloom. Assign the same Stone_Pumpkin MeshRenderer as ShellGrows to Shell. Drag the new material into Facets. Leave the existing components, animation, colliders, FSM and events intact. Only use on the Christmas core.
4. The component follows the resized sphere collider until the shell disappears. It then follows the revealed core bounds, opens for 0.64 seconds and finishes its spark burst at 1.15 seconds. One two-sided opaque mesh, up to 192 triangles in normal playback. No new physics, particle systems or real lights. Geometry updates stop after the burst.
5. Compare at 3 m and arm's length, from front and side. Look for floating leaves during emergence, clipping in the fork, flicker at handoff, incorrect scale and a delayed burst. If the collar jitters, follow the exact visual center from ShellGrows.Follow instead of the collider's thresholded updates. Check seated height, both eyes, Quest frame time, PC, pooling twice, interruption before crack, and Halloween without the effect. Confirm unchanged planting and room completion.
6. Keep the original until the comparison is approved. To undo the test, restore the original prefab reference and remove the test variant and its unused assets.

The two C# files compiled against the project's Unity 6000.3.10f1 and Assembly-CSharp assemblies. Shader import, prefab wiring and headset tests remain open.
