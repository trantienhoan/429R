# One song at a time: what was wrong, what changed, what was measured

2026-12-26. Audit: [BGM-Audit.md](../plan/music/BGM-Audit.md). This is the clean-up before the Christmas soundtrack: no new song, no song edited.
Tested in the Unity Editor only. **Nothing here has been heard in a headset yet. The switch is on.**

## What was wrong

| From the audit | Checked | Now |
|---|---|---|
| Radio and fight song together when a room's fight starts | Real, in all four rooms: 92 to 101 ms, both at full loudness (the broken radio stays 0.1 s) | None. The radio is silent before the fight's first note, and still breaks as before |
| A radio that turns up in a fight | Real: both played as long as both stood there (4 s in the test) | The radio waits. It starts when the fight is over |
| Bonus rounds find other music only once a second | Real: a new radio played 0.7 s over the round's song | None. Every radio and fight song is told at once |
| Living Room and Playroom fight songs can't be found or muted | Real, and two faults more (found here): the song fell silent for 0.45 s and 1.1 s in a loud fight, and after 127 s (Playroom 182 s) the rest of the fight had no music at all | Both play like the Bedroom fight's song: again and again until the mini boss is down |
| `Rooftop_Song` over the rooftop radio | Not real. Its volume has been 0 since 23 December, as the owner asked. It is only the clock of the tree fight, and was left alone | Same |
| Picture puzzle beside a radio | Not real: the radio waits and goes on where it was | Same |
| Boxing, Face Workshop, Ball Valley, Dreamland, Back Road | Not real. Dreamland's records fade into each other for up to 1.2 s, on purpose | Same |

Found here too: after a bonus round muted a radio, that radio stayed silent for its next songs if it was still there. It now waits and goes on.

## What changed

- **One rule in the Playlist Player** (radios and fights): of all playlists only one is heard. A fight comes before a radio, the newest first, and a bonus round's or boxing match's own song before all of them. The others wait where they are and go on afterwards.
- **The Living Room and Playroom fights** (`-EnemyManager 2` and `3`) have a Playlist Player, as the Bedroom fights do. Same two songs, same loudness. The FSM action that breaks the radio is untouched.
- **Five games say when their song starts and ends:** Whack, Boxing (bonus and gate), Paint Bees, Face Workshop. Two lines each. Their old mute stays for everything else.
- No radio prefab, timer, beat, boss trigger or sound effect was changed.

## Switches

- `Tools > 429 Game > Audio > One Song At A Time > Back To Before`: the scene exactly as it was, and songs play over each other again. `... > Set Up` puts it back. Save the scene after either. Both were run: Back gives the old scene file line for line, Set Up the new one.
- `One At A Time` is also a tick on every playlist in `Assets/Data/Music`.

## What plays where (heard, before and after)

| Place | Before | After |
|---|---|---|
| Start rooftop, green path, hat tables | Silence | Same |
| Storage | Radio 0.67, then Spider Queen 0.64, 92 ms together | Same songs, none together |
| Bedroom | The same, 96 to 101 ms together | None together |
| Living Room | Radio 0.45, then Calamity Livingroom 0.64, 94 ms together. Silence after 127 s | None together. Goes on until the fight is won |
| Living Room with the barrels | No radio there: silence until the fight | Same |
| Playroom | Radio 0.45, then Calamity Livingroom 2 0.64, 93 to 95 ms together | None together |
| Bonus round after the Bedroom | No song | Same |
| Bonus rounds after the Living Room and the Playroom | One song 0.60. A new radio 0.7 s over it | One song, nothing over it |
| Rooftop and tree fight | The rooftop radio 0.45 | Same |
| Last boss, his chest | Silence: the radio falls into the purple hole | Same |
| Ending | Thank You song, 30 s, then silence | Same |
| New run | Silence, nothing left over | Same |
| Fight Club, Boxing Arena | One song 0.60 | Same |
| Ball Valley, both | One song 0.50 | Same |
| Bowling, Archery, Infinity Hammer | No song | Same |
| Face Workshop | One song 0.50, the round 28.0 s | Same, 28.0 s |
| Dreamland | The gramophone, records fade into each other | Same |
| Back Road, caught, RETRY, HOME | No song | Same |

## Tested

The log samples every frame which music is really audible: not muted, not at volume 0, not paused, not dropped by Unity.

| Test | Result |
|---|---|
| Four rooms, radio to fight, normal speed | 0 ms together, no gap. Christmas and everyday theme |
| Radio smashed, skipped, a second radio, a radio in the middle of a fight | One song every time. The radio breaks, and its song is gone |
| Fight song put on to its end | It starts again. It ends when the mini boss is down |
| Pause in a fight, with a radio waiting | Silence, then the fight's song from the same place. The radio stays quiet |
| Coin revive | Silence for the 4 s of the flip, then on from the same place |
| Game over | Silence, a new run, nothing left over |
| Both bonus rounds with a song | One song, also with a new radio in the middle. Afterwards the radio goes on |
| Tree fight, last boss, ending, new run | Both themes. The tree fight takes as long as before (150 s in the test, before and after), the boss comes, the chest opens |
| The six gate games, paused and left halfway | One song or none, silence at home |
| The play-through bot, the whole main game, 32 min, all three bonus rounds played | 0 ms together from the first rooftop to the new run. Living Room fight 205 s and Playroom fight 259 s with music all the way. Boxing 90.0 s, Whack 60.0 s, tree fight 120.0 s from start to fade, as set. The bot fought the last boss for 7.5 minutes without winning, so a script knocked him down; the ending and the new run then came by themselves |
| Bot run before the change, for comparison | 98 and 99 ms together in Storage and the Bedroom, stopped in the Living Room |

## Not tested

- Paint Bees: no round or gate uses it now. It has the same two lines as the others.
- How it sounds in the headset: whether a radio that stops at once feels right when a fight begins, and whether the Living Room and Playroom songs are nice when they start again.

## For the Christmas soundtrack

- A room's or fight's song: change the songs in its playlist in `Assets/Data/Music`. Nothing else.
- A new place with its own song (the last boss, the start rooftop): a Playlist Player there, with Punch To Skip off, takes its turn by itself.
- A game with its own song: call `PlaylistPlayer.GameSong(this)` when it starts and `GameSongOver(this)` when it ends.
- Songs change hard today: one stops, the next starts. If the new songs should fade into each other, the one place for it is `Sort()` in `PlaylistPlayer.cs`.
- `Rooftop_Song` must keep its length or its FSM: it is the tree fight's clock. Put a new rooftop song somewhere else.
- Silent today, so free for a song: start rooftop, green paths, hat tables, the bonus round after the Bedroom, last boss, bowling, both ranges, Back Road.

## Where things are

- `Assets/Scripts/Audio/PlaylistPlayer.cs` (the rule), `MusicPlaylist.cs` (the tick), `Editor/OneSongMenu.cs` (the menu). New playlists: `Living Room Fight`, `Playroom Fight`.
- Logs of every run and the tools: `Documents/429R_claude_backups/2026-12-26/music` (`logs`, before_ and after_).
