# 429 | Last Stand selected

The active Christmas Battle, Living Room Fight, Playroom Fight, Bee Swarm and Last Boss playlists now reference Assets/Audio/Music/Christmas/09-Last-Stand.wav. The 84-second stereo loop combines the original 24-second audition and its continuation, bridges a short dropout at 54 s, wraps the tail over the first downbeat and matches the existing music at about −20 LUFS. Preview [Last-Stand-Combat.mp3](Boss/Last-Stand-Combat.mp3). Master [Last-Stand.wav](Boss/Last-Stand.wav).

Playlist fades changed from 0.30 to 0.12 s on the four regular playlist players. Swarm uses its existing separate fade. Everyday, radios and other activities are unchanged. Verify playback, looping and warning audibility in Unity and headset. ChristmasMusicMenu leaves existing playlists alone. Recreating deleted lists from the original eight-song setup would restore their old choices. Keep these five serialized assets and the new WAV with its meta together.

## Earlier audition notes

Two short original sketches for comparison. Keep them outside Assets until the direction is chosen. These excerpts need longer arrangements and tested loop points before shipping.

- Knight Rally, 32 seconds. Try the bright galloping strings in Storage and Bedroom. Source is music-32s-a599fec173ba.wav.
- Last Stand, 24 seconds. Use its heavier rhythm as the reference for Living Room and Playroom fights and reserve the full guitar and brass arrangement for the giant. Source is Boss/music-24s-c3fa9f08e5a0.wav.

## Claude implementation after approval

1. Leave exploration radios cozy. Compare both sketches against the same 20 seconds of fighting at matched perceived volume. Listen for whether the first second makes the enemy arrival obvious and whether the player can still hear attack cues.
2. Follow Assets/Resources/Christmas Music.asset and Assets/Data/Music/Christmas. Battle currently lists tracks 04 then 05. Living Room Fight and Playroom Fight both use 05 alone. Bee Swarm lists 05 then 04. Last Boss uses 06. Preserve existing playlist GUIDs and Everyday behavior. Check ChristmasMusicMenu before rerunning setup.
3. Use the existing encounter start and end events. Keep one music owner and avoid restarting per enemy. In PlaylistPlayer audition a 0.10–0.15 s fight fade-in and 0.6–0.8 s exit. Stop or fade the radio down before the first combat downbeat. Check the separate FightMusic component on manager 4, which uses its own fadeSeconds for both directions. Inspect serialized overrides. Keep exit smooth if shortening the entrance.
4. For the giant, save the strongest downbeat for the first hit or timed wake. Check the existing boss music start event before moving it. Avoid a second music source during transformation. Keep SFX, warning cues and music volume settings intact.
5. Build 60–90 second arrangements with variation, audition at least three loop joins on the imported clips and test short fights, reinforcements, death, victory and room changes. Verify one sustained BGM, no clicks, no missed first beat and audible warnings on Quest and PC VR. Keep test captures private.
