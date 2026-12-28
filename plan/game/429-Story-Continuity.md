> Reference copy • [Open current project source](../../docs/429-Story-Continuity.md). If the files differ, use the current source.

# 429 — Story continuity plan

24 December 2026 · Handoff to Claude Code · Documentation only

**Completed handoff.** Use [429-Story.md](../../docs/429-Story.md) for current story decisions. The earlier owner notes identify the evil pumpkin as the captor. The timing and location of the capture remain open. This plan records the initial review.

## The promise to the player

You are the Knight. You swore to protect the Green of the World. The Green Fairy keeps its power safe, and forces from the dark world below want to steal it. This Christmas, evil snowmen have summoned swarms of bugs. Follow the Fairy's fading light, recover the Green Seed piece by piece, and fight for her freedom. Every time you fall, you come back.

This is a short retelling for the team. Keep the Knight as the playable hero and the Fairy as the keeper of the Green, with agency of her own. She evades danger, guides the Knight and sees him off. Let the player feel the bond through action. The creative direction is “we fight till we die” and “we are not going to stop until we make it.” Keep play physically manageable and healing and breaks voluntary.

## 1. Create one durable project memory

Claude, create **docs/429-Story.md** as the maintained story reference. Read existing project instructions and story notes before writing. If a maintained equivalent exists, consolidate there and use a short link at the agreed path. Put a concise story reminder near the top of root **CLAUDE.md**, creating it if missing. Preserve unrelated instructions. Use the existing next-session notes only as a pointer. Do not copy the story into multiple memory files.

Suggested reminder for CLAUDE.md

> Before changing 429's story, GAMESTAGES, characters, themes, saves, environment art, tips, rewards or trailer, read docs/429-Story.md. Keep the Knight's duty, the Fairy's role and the player's current story state consistent. Flag conflicts with established lore. Record confirmed story changes and their source in that document in the same change. Keep proposals separate.

In the reference, use four sections labeled Owner-confirmed story, Implemented events, Open questions and Change history. Put the short premise first. Add a table of route, trigger, what the player sees, what they learn and evidence. Use project-relative paths and searchable symbols. Date each change. If game behavior conflicts with the owner's direction, document both and request a decision before revising canon. A model name, an old comment or a pending design idea cannot establish lore.

## 2. Verify the playable sequence

Evidence below comes from the project source and serialized settings. Recheck the current project before recording exact event order. Paths starting Story or Adventure are under Assets/Scripts. Check GAMESTAGES in Assets/Scenes/2 Game Scene.unity and the AdventureFlow runtime changes together. Adventure Settings currently selects Everyone. A previously exported PC build can differ.

| Beat | What to preserve | Evidence |
|---|---|---|
| First meeting | The Knight follows a weak green light and fading calls in the dark. At the purple prison, the Fairy narrowly teleports away from the falling attacker. A flash and gloves are left behind. No guide Knight on this first approach. | StoryStart, StoryDarkWalk, StoryWeakFairy, StoryFairyActs |
| Return before victory | The jail is empty. The guide Knight and gradual light mark the path. A lost attempt starts at the opening rooftop without replaying completed teaching. Distinguish a checkpoint load and a revive from a new attempt. | StoryStart.Mode, Story_Met_Fairy, Story_Boss_Beaten, per-slot load and game-over handling |
| Four rooms | Storage → Bedroom → Living Room → Playroom. Layouts and challenges vary. The laughing target, defenders and recovered seed pieces carry the chase. Describe exceptions by variant. A lost target accidentally breaking is a bug. | Adventure/RoomPlan.Rooms, Encounter, RoomSets, AdventureFlow, StorySeed |
| Pursuit | Where the boss escape plays, a decoy reacts, runs and vanishes in black smoke. The real foe arrives later. The active config is RunAndSmoke, with seedOnBoss off. Main-story pickups echo the Fairy's light and voice. | StoryBossEscape, Story Boss Escape Settings.asset, Story Seed Settings.asset |
| Rooftop | The Knight brings the pieces to the rooftop, plants the seed and protects the growing tree. Its strength reflects collected pieces. Keep the shorter route and its tree defence. Optional gates are side activities. Gate challenges may contribute pieces. | AdventureFlow, RooftopRest, StorySeedsFlight, SeedTreeHealth, SeedTreeLeaves, GAMESTAGES |
| Final confrontation | The giant holds the Fairy in a glass jar inside the purple lock to take her Green Power. Defeating the giant frees her. The old visible energy line is disabled. | StoryFairyJar, GAMESTAGES wait, StoryEnding |
| Farewell | Green dust spirals together. The free Fairy appears, celebrates, says goodbye and teleports away **before** the reward chest falls. Opening it reveals the Boss Seed and the existing celebration. Keep the recorded farewell and avoid extra exposition. | StoryEnding, Story Ending Settings.asset, Treasure_Chest_GAMEOVER |
| After victory | On a cleared slot the Fairy is free at the start with her choice board. Check the replay and gate routes. Preserve each slot's history. | StoryStart.FairyFree, StoryFairyBoard, StoryFairyActs, Thank For Playing |
| Secret victory | In eligible rooms or Gate 1 a laughing target can grow into the real final boss. Beating that boss early earns the ending. Keep this distinct from accidental out-of-bounds progression. | Story/EarlyWin, PumpkinBossBrain, Story Ending Settings.asset |

The end title configured in Story Seed Settings is “THE GREEN PROTECTOR” with “I will do it again and again.” Verify visibility in the current route before quoting this as on-screen dialogue. The owner's motto guides the design. It need not become another tutorial prompt.

## 3. Keep the worlds consistent

- Christmas uses evil snowmen, the laughing snowball, the giant snowman and summoned insects. Halloween uses pumpkin imagery. Internal Pumpkin names can still drive winter assets. Keep the Knight, Fairy, Green and rescue goal consistent. Verify actual theme mappings before choosing a portrait, tip, subtitle or trailer shot.
- Keep the first laughing attacker, room runner, mini-boss, giant and throwable snowballs distinct in the reference. Document the secret transformation specifically. Avoid implying every snowball is the final boss.
- Separate the Green as the protected power, the Fairy as keeper, seed pieces as gameplay progress, the planted seed, the tree and the final Boss Seed. Inventory IDs, armor names, shop currency and run buffs do not establish their mythological origin.
- Keep the three gates optional. Free-play scores and seasonal challenges do not change the story unless a confirmed story transition fires. Do not present skipped barrel stages as required scenes.

## 4. Story gaps and optional visual ideas

1. The opening shows an escape. The finale shows captivity. Who captured the Fairy, where and when? The reviewed opening and ending do not settle this. Keep the gap explicit. A proposed bridge is a wall puzzle showing a purple lock closing around a trail of green sparks. Check other footage and scripts before proposing new implementation.
2. The owner has used “underworld”, “dark side” and “shadow land”. Keep these as descriptions until a formal name is approved. The Green's exact origin and the relationship between the Boss Seed and the planted seed remain open.
3. Optional wall-picture sequence for future work. Storage shows the Knight's oath. Bedroom shows the Fairy protecting the Green. Living Room shows the winter invasion and summoned bugs. Playroom shows a clue to the prison. Let the player piece the images together. Avoid revealing the secret win or adding mandatory reading. These are proposals only.

## 5. Definition of done

- Confirm the maintained note exists, the root reminder points to it and a fresh session can locate it from the repository. If a fresh session cannot be tested, report that explicitly. Keep paths relative so they survive a machine change.
- Check three opening modes, normal and early victory, both themes, quit/load, defeat, revive and optional gates against source. Mark pending runtime checks. Preserve all existing progress and game files. Do not start Play mode, change code, alter builds or commit for this documentation task.
- A new collaborator should be able to answer who protects the Green, who keeps it, why the villains want it, what changes after death or victory, and why the Fairy disappears before the chest lands. Report changed paths, contradictions, unverified beats and any decisions needed from the owner.
