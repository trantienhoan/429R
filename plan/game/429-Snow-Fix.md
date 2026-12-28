> Reference copy • [Open current project source](../../docs/429-Snow-Fix.md). If the files differ, use the current source.

# 429 Christmas snow fix for Claude Code

Keep the current art. Snow belongs on exposed tops. Keep a soft lip along open edges. Remove white shelves under coping stones, patches between stacked blocks, snow on downward faces and floating snow after openings change. Start on the rooftop. Leave gameplay, colliders, saves, lighting and Halloween intact. Preserve concurrent edits.

## Identify the responsible renderer first

1. Reproduce at standing height and from below in Christmas Play mode. Pause after the walls finish rising. Record the active prefab, full transform path, mesh and material for one bad patch. Capture the same view before and after each diagnostic toggle. Check both Rooftop_Base_Z and Rooftop_Base_Kit where used. The kit builder disables legacy geometry and installs different battlements. Do not assume the two share cap placement.
2. Temporarily hide only the nearest Xmas_Snow_Caps renderer. If the patch goes away, inspect the mesh and its parent. If a cap remains active on a disabled or replaced wall, fix its activation or attachment before changing geometry. If the patch remains, temporarily disable _SnowTop on a temporary material copy on the affected renderer. If neither helps, inspect the base texture, palette mask, duplicated renderers and baked lighting. Undo diagnostic changes. Do not change a shared material globally.

## Fix the confirmed cause at its source

- **Cap meshes.** Assets/Scripts/Themes/Editor/ChristmasThemeSetup.cs, PlanSnowCaps and BuildSnowCaps. The generator targets Rooftop_Base_Z in the raised pose. Upward faces with normal Y above 0.9 and average height above 0.4 m can still be sheltered. The existing HeightField.Top drapes only near edges over small obstructions. It does not reject all covered cells. The 3 cm overhang, variable 3.5 cm droop and underside ring above 1.9 m are deliberate. Keep exposed lips. Suppress them at shared or blocked edges.
- During the Editor bake, build the height field from relevant solid architecture in its final pose. Exclude disabled replacements, old caps, effects and temporary props. Compare the highest surface with the supporting stone plane at the same XZ before adding snow thickness. Start with a 5 mm tolerance and check sloped and nearly coplanar surfaces. Reuse the existing grid. Test corners and center of each cell, subdivide or clip mixed cells, and emit no triangles under an obstruction. Keep exposed parts of partially covered ledges. Restrict overhang and rim triangles to open borders. Check triangle winding and mirrored transforms if a true bottom face becomes a candidate. Keep each cap in the correct moving parent's space.
- Regenerate changed meshes in place, preserve references, then rebuild both doorway cap variants using Assets/Scripts/Story/Editor/GreenPathMenu.cs. Check that opening either doorway removes its cap without taking neighboring snow. Review generated diffs before keeping them. Avoid broad theme rebuilds that overwrite unrelated edits.
- **Shader coverage.** Assets/Shader/XmasSnow/XmasSnowForwardPass.hlsl, ApplySnow uses local/rest normals, a configured up vector and a height cutoff. Check the up vector in the object's assembled pose, imported axes and smoothed normals. For sheltered ledges bake an exposure mask on the affected assets or separate the covered faces into a snow-free material region. Default unaffected meshes to existing behavior. Preserve rest-space snow on tumbling fragments and palette snow on characters. Update the generator if changing generated shader code. The checked-in Rooftop_Kit_Wall_Snow_Mat_Xmas material is referenced by Bowling_Arena, so verify usage before editing it.

## Acceptance

- Compare matching close views of a tall pillar, lower ledge, stacked corner, gate arch, both open doorways and one affected prop. Include eye-level and low-angle views. Inspect wall rise, break and reset. No floating caps, buried strips, light leaks, z-fighting or missing snow on clear tops.
- Switch Christmas to Halloween and back. Check one rotating broken object. Keep changes offline where possible, with no per-frame raycasts, new cameras or per-block Update scripts. Report mesh triangle and draw-call changes.
- Return the root cause, exact assets changed, before/after captures and untested cases. Distinguish Editor validation from a rebuilt PC player. Do not overwrite the current trailer build.
