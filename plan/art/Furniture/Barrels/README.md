# 429 | Castle barrels

![Oak and cursed finishes, breakup and turnaround](Castle-Barrels.png)

Use a single year-round finish per barrel type. Match the original prefab dimensions, lid openings, UVs, pivots, colliders and break seams. The drawings guide the finish. Existing models determine stave count and fracture pieces.

| Prefabs | Finish |
|---|---|
| Wood_Barrel and Wood_Barrel2 | Honey lip #E9A353, caramel staves #B96328, cocoa underside #60351F. Two slate hoops #29384F, sparse rivets and one upper diamond in brass #F4BF52. Paint fittings into the texture. |
| Wood_Barrel_1 through _8 | Cherry #801E25, orange fissures #FF741A with a narrow #FFD35B core. Preserve the existing cursed glow controls and scripted openings. |
| Wood_Barrel_9 | Keep the ordinary finish and existing Jack mechanics. Exclude from the spider selection. |
| Wood_Barrel_Drop, Wood_Barrel2_Drop and Wood_Barrel_Jack_Drop | Match the source finish and hoop positions. Trace shared Jack debris before choosing a variant. Keep current physical piece count and interaction. |

Avoid global edits to shared floor or bedroom metal materials. Use scoped shared barrel materials or atlas regions. Keep the diamond small and matte so it reads as a fastener. Check from above while held and from below when thrown.

![Six spider barrel poses](Spider-Barrel.png)

## Animation notes

Use the [gameplay plan](../../../game/429-Spider-Barrels.md) for activation, hit rules and timers. Images exaggerate the lift for visibility. Keep the physical shell aligned. Use four pairs of legs even when a pose hides the rear pair.

- **Hide** — identical to ordinary oak from every angle. No eye glow or toes.
- **Peek, 0–0.25 s** — first knock, lift the lip just enough to show two pink eyes and the front toes.
- **Unfold, 0.25–0.65 s** — second knock, unfold eight legs. Keep the abdomen hidden. At 0.65 s lock the heading.
- **Brace, 0.65–0.95 s** — bend the knees and hold for a readable beat before the charge.
- **Charge** — alternate two groups of four feet. Tilt the shell slightly forward. No added rigidbodies or per-foot effects.
- **Crash** — hide the shell rig as existing fragments and one real spider appear. Use existing stars for 1.8 s. Spiral eyes are optional if the face supports them.
- **Chase** — return to the normal spider attack animation. The sheet shows Christmas. Use the existing orange spider for Everyday. Match the visible head and legs to the spawned skin.

See the [seasonal spider sheet](../../429-Art/Enemies/Spider.png). Test both skins against snow and dark floors from 3 m.
