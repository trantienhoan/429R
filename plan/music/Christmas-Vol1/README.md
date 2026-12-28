# 429 | Christmas soundtrack • Volume 1

Read the [live BGM overlap audit](../BGM-Audit.md) before wiring the new tracks. The active rooftop song also controls gameplay timing.

Claude Code handoff • 26 December 2026 • PC VR and Quest

Implement seasonal music using the eight finished loop edits here. Listen to the MP3 previews first. Import only the stereo WAV files from WAV/. These are full new arrangements in the directions of the earlier samples. The adjacent Christmas-Samples folder contains short auditions only. Numbers here follow this release and supersede the earlier proposed list.

## Track sheet

| File and preview | Length | LUFS-I | Peak dBTP | First use |
|---|---:|---:|---:|---|
| [01 The Knight Before Christmas](MP3/01-The-Knight-Before-Christmas.mp3) | 2:55.52 | −20.0 | −4.0 | Quiet rooftop, menu and return to hub |
| [02 Something in the Presents](MP3/02-Something-in-the-Presents.mp3) | 2:57.56 | −20.0 | −2.9 | Storage and Bedroom radios |
| [03 Midnight Toyshop](MP3/03-Midnight-Toyshop.mp3) | 2:56.68 | −20.0 | −5.8 | Living Room and Playroom radios |
| [04 Snowballs Everywhere!](MP3/04-Snowballs-Everywhere.mp3) | 2:53.00 | −20.0 | −2.8 | Early spider and snowman waves |
| [05 Trouble Under the Tree](MP3/05-Trouble-Under-the-Tree.mp3) | 2:54.44 | −20.0 | −2.9 | Late roach and bee fights |
| [06 King of the Snowmen](MP3/06-King-of-the-Snowmen.mp3) | 2:58.16 | −20.0 | −6.4 | Actual final boss battle only |
| [07 Run, Little Knight!](MP3/07-Run-Little-Knight.mp3) | 2:56.40 | −20.0 | −7.5 | Back Road chase |
| [08 Christmas Playground](MP3/08-Christmas-Playground.mp3) | 2:52.44 | −20.7 | −1.6 | Gate 1 Archery and Infinity Hammer, Gate 3 Snow Bowling |

Each WAV is 48 kHz stereo PCM16. The edit wraps through a 480 ms equal-power crossfade near the tail and continues at the next source sample at the file boundary. Loop the entire file. No silence padding, extra intro or second crossfade on the same clip. The music is free-running. Do not depend on an exact tempo, use it to count a round, or align actions to the beat. The exports were measured and decoded, with listening checks on joins and excerpts. In-engine testing remains open.

## 1. Protect the current game

Read CLAUDE.md, inspect git status and coordinate Unity ownership. Work only on the music integration. No overwriting existing audio files, GUIDs, user scene edits or shared playlist data. Record a baseline of each mode in the active build scene, including which AudioSources own the song, their routing, spatial blend, volumes, fades and exit conditions. Check both kit and legacy prefab references. Static setup scripts alone do not establish which path is active.

Use Game.Themes.ThemeState.Is(ThemeState.Christmas) and one reversible music override switch. The inspected Resources/Theme State.asset is Christmas. Do not force the theme. When off, Halloween, or missing a binding, use the original source for that context. Resolve before starting playback or suppressing the default. A missing clip must never leave the mode silent or play two scores. No music in deliberately silent moments.

## 2. Import and audition

1. Copy the eight WAVs once into Assets/Audio/Music/Christmas/ or the project's current equivalent. Retain these exact basenames. Make re-import idempotent. Keep MP3s, audition files and docs outside Assets. Check .gitignore, LFS and project asset policy before staging. Do not add duplicate in-game copies.
2. Inspect Assets/Scripts/Audio/Editor/MusicPlaylistSetupMenu.cs. Start with its long-song approach, Vorbis quality 0.70, streaming and stereo. Preserve sample rate initially. Verify loading and loop behavior on target hardware. Keep long clips out of Decompress On Load unless profiling demonstrates a specific need. Check that build-time processing does not undo the settings.
3. Provide a serialized eight-slot Christmas music set plus one switch. Use direct references and validate completeness in Editor. Avoid per-frame lookups. Reuse existing mixer routing, music gain, mute and pause. Do not route combat SFX, bells, voices, reactive knocks or radio scratch through a new music fade.
4. Prototype 01 → 02 → 04 → 01 first. Anchor transitions to the game's existing state changes. Use at most two simultaneous music streams while switching. Start with a 0.6–1.0 s transition for exploration and about 0.3 s on combat entry. Avoid hard cuts where possible, respect deliberate radio destruction and existing fades, and skip transitions between identical clips. Cancel pending fades on death, retry, scene change or new ownership.

## 3. Route music at the actual owners

### Rooftop and rooms

- Identify the actual lobby speaker before assigning 01. Keep Rooftop_Song in the kit's Info → Roof_Start intact. It times tree defense and AdventureFlow.TreeTime can stop it to advance the game. Verify both kit and legacy paths. If there is no hub speaker, use a scoped 01 source only during idle hub time, stopping it on entry to any other activity. Let the opening narration, Green Path and fairy dialogue keep their current priority.
- Assets/Data/Music contains Bedroom Radio, Livingroom Radio, JACK Radio, PlayGround Radio and Battle. Assets/Scripts/Audio/PlaylistPlayer.cs creates a child speaker and supports Skip, Stop and a fight completion bool. Preserve these. Use seasonal references or separate playlists. Keep the room's identity on first play, then allow a real change on punch. Suggested rotations are Bedroom [02,03,01], Livingroom [03,02,08], JACK [08,03,02], PlayGround [08,01,03]. Confirm the actual Playroom owner. Keep spatial blend, cooldown, scratch, break and held-object tap behavior. Breaking a radio must leave it silent until a legitimate next owner takes over.
- Avoid editing shared static playlist arrays in place. Check that shuffled playlists actually start with the intended first song. Do not run the old music setup menu simply to overwrite existing playlists. Verify it can still run without removing the seasonal references.

### Combat and finale

- In Assets/Scenes/2 Game Scene.unity trace the active -EnemyManager 0 and 1 Battle playlist and legacy disabled PlayMaker actions. Prefer [04,05], respecting WhiteSpiderDown and BigSpiderDown. Check managers 2 and 3 for direct Calamity_Livingroom clips or their current replacements. Use 05 there. For manager 4 use 05 then 04 via Assets/Scripts/Enemies/FightMusic.cs, preserving its radio destruction and fade. Keep the exact existing damage, progression and cleanup actions. Do not re-enable hidden audio actions.
- Start 06 once on genuine final fight entry and stop on defeat, player death or exit. Inspect GAMESTAGES and live boss activation. BossFightSky.cs includes wait, fairy reward and Thank For Playing as scenery states. Never copy that entire list for music or depend on Boss_Area being enabled. A regular snowman or an early shortcut encounter must not trigger the finale by name alone.
- Leave the seed planting and story reward cues intact. Preserve Thank_You_For_Playing_Song and ThankYouDance timing. The current dance has authored timing at 112 BPM. Keep the 60 and 90 second puzzle tracks and any clock-dependent music. Do not swap these references globally.

### Back Road and Gates

- In Assets/Scripts/Runner/BackRoadRunner.cs and BackRoadRunner.Solo.cs bind 07 to Phase.Chasing. Start once per run. Pause with the actual runner, resume from the same position, and release on catch, results, abandonment, return and disable. Suppress the hub only while the run owns music. Keep Riddle Gate answers, wrong-door bonks, giant warnings, footfalls and pickups audible. Do not restart 07 for every obstacle or puzzle.
- For Gate 1 inspect FreeGamesField.cs, SlimeFieldGame, FieldBowGame and FieldHammerGame. Play 08 during active games, restore the lobby bed on return. Check actual entry points rather than only swapping Shooting_Slimes. For Gate 3 use 08 during SnowBowlingGame where independent of timers. Preserve BallValleyGate's current multi-part song, pause, pitch and field shrink. Check WinterGames.cs. Keep Gate 2 ArenaGame and FightClubGame on their existing music pending a dedicated timed boxing arrangement. Never change a game clock for the music.
- Leave Dreamland's selectable records alone. Keep other trial music, win stingers and loss cues. Remaining phase-two requests are dedicated timed puzzles, boxing, Gate 3 and victory plus the proposed twelve short jingles. These assets are outside this delivery.

## 4. Mix and confirm

Start lower than the existing mix if necessary. Check the transition into 05's stronger brass against enemy warning sounds and 07 against running speed cues. Listen for fatigue from high bells and the sparse plucked accents in 08. Keep voice, direction-sensitive cues and danger warnings clear in both ears. Do not achieve loudness by compressing the whole master. Keep a shared volume/mute control and preserve radio positional behavior.

| Test | Acceptance |
|---|---|
| Loop | With Unity's imported WAV source, audition two wraps of each in isolation and at least one wrap during play. Seek near the end for a quick first check, then run normally. No codec gaps, clicks or unintended restarts. Check musical phrasing too. |
| Lifecycle | Test rapid exit and retry during fades, death, scene reload, pause, track skip, radio smash, mode switch and muted start. No lingering sources, missing volume restoration or cumulative volume drift. |
| Adventure | Run all rooms including secret entry, coin outcome, combat, final boss and ending. Verify no doubled score, changed wave logic, missing speech or loss of dance sync. |
| Minigames | Enter and leave each gate twice, run past a full song in Back Road, pause around a puzzle and confirm intact timed modes and results. |
| Fallback | Disable one reference in a test copy. Verify original music. Check Halloween and switch-off parity with baseline. |
| Hardware | Profile streaming CPU, memory, first-play load spikes and simultaneous voices on PC VR and Quest. Check standing and seated mix. Label untested hardware clearly. |

Return changed files, actual state-to-clip bindings, import settings, in-game captures, loop and transition results, device measurements, known issues and rollback instructions. Keep all unrelated project changes. No external publishing.
