# The Christmas soundtrack in the game

User, 2026-12-26: "now put in the Christmas soundtrack". The songs and the plan: [plan/music/Christmas-Vol1/README.md](../plan/music/Christmas-Vol1/README.md).
One song at a time comes from [429-music-cleanup-progress.md](429-music-cleanup-progress.md).
**In the game since 2026-12-26, switched on, tested in the Unity Editor only. Not heard in a headset yet, not tried on Quest.**

## What plays where (only in the Christmas theme)

| Place | Song | Every day |
|---|---|---|
| Start menu, start rooftop once it's light, back there after a game | 01 The Knight Before Christmas | silence |
| Storage and Bedroom radios | 02, 03, 01 | their radio songs |
| Living Room and Playroom radios | 03, 02, 08 | their radio songs |
| JACK radio (rooftop, tree fight) | 08, 03, 02 | its songs |
| PlayGround radio | 08, 01, 03 | its songs |
| Storage and Bedroom fights | 04, then 05 | Battle |
| Living Room and Playroom fights | 05 | Spider Queen songs |
| Bee swarm (-EnemyManager 4) | 05 and 04 in turn | its songs |
| The last boss, from his coming till he falls | 06 King of the Snowmen | silence |
| Back Road, from the giant's drop till the catch | 07 Run, Little Knight | silence |
| Archery, Infinity Hammer, Snow Bowling | 08 Christmas Playground | silence |

Silent as before: the opening, the first dark walk to the Fairy, the green paths, the hat tables. As before with their own
song: boxing, Ball Valley, the bonus rounds, the puzzles, Dreamland's records, the ending. `Rooftop_Song` is untouched.

## How it's made

- `Assets/Resources/Christmas Music.asset` (`SeasonMusic`): the switch **On**, which playlist stands in for which, and the
  places' playlists. An empty slot or a playlist without a song: that place is as it is every day.
- `Assets/Data/Music/Christmas/*.asset`: twelve playlists: songs, order, loudness, seconds in and out. The everyday
  playlists, the scene and the prefabs are not changed.
- `Assets/Audio/Music/Christmas/*.wav`: the eight files as delivered (same SHA256), Vorbis 0.70, streamed, stereo.
- `SeasonPlaces.cs` makes itself with the game scene and plays the places' songs; `PlaylistPlayer.cs` asks `SeasonMusic.For`
  what to play, and can fade and go round without a gap; `FightMusic.cs` asks `SeasonMusic.Swarm`.
- Menus: Tools > 429 Game > Audio > Christmas Songs > **Set Up** (makes only what's missing), **On** (tick), **Check**.

## What was tested (Editor, throwaway save, a log of every sound source each frame)

| Test | Result |
|---|---|
| Start menu, picking a slot, the first dark walk | 01, then silence |
| All four rooms: radio, skip by hand, smashed, a second radio in the fight | Right songs. A radio and a fight song are never heard together |
| Tree fight, last boss, ending, new run | JACK radio, 06, silence, `Thank_You_For_Playing_Song`, 01 again |
| Archery, Hammer, Snow Bowling: play, pause, leave halfway | 08 stops in the pause, goes on; 01 goes on after |
| Ball Valley, Fight Club, Arena, painting booth, two bonus rounds, a picture puzzle, Dreamland's records | Their own songs, alone; 01 waits and goes on where it was |
| Back Road: caught, RETRY, left halfway | 07 from its start each run, silence at the results |
| Down and back up; game over from a room, the rooftop and the last boss | The song stands still under the coin and goes on; at a game over it's gone in under a second |
| Each looping song put on to its last 2 s | Goes round with no gap. Fights with two songs change over with a 0.8 s fade |
| Places changed 40 times in 9 s (nobody can) | Never two songs that stay |
| The play-through bot: the whole main game in its natural order, 20 min (the last boss knocked down by a script) | The right song in every room, the tree fight, the last boss and the ending. Two songs together: never. 01 then went round for 30 min without a gap |
| **Off**, a playlist without songs, an empty slot, the Halloween theme | The everyday songs. With **Off**, rooms, tree fight, last boss, ending, range and road sound as before |

Two songs are heard together only while one fades into the other: 0.15 to 0.6 s, going between the start rooftop and the back
road or a gate game.

## Good to know

- **Loudness.** The songs come at -20 LUFS. That's about the same as the Living Room and rooftop radios, but some 4 to 5 dB
  softer than the everyday fight songs, and 2 dB softer than the Bedroom radio. The fights and the last boss are at full
  volume already; louder needs louder files from the owner.
- Loudness of one place: its playlist in `Assets/Data/Music/Christmas`, **Volume**.
- The first song of a place: the first in its list (they aren't shuffled).
- A pause (menu, puzzle, coin) stops a song; what has to go is gone when the sound is back.
- The bee swarm (`-EnemyManager 4`) has its songs, but it isn't in the way through the rooms today.
