# 429 | Background music overlap audit

26 December 2026 • Unity Editor • 2 Game Scene • Christmas theme • existing music

Scope is diagnosis. No Unity source, scene, prefab or imported audio changes. This run used the project's main-game Play-Through Bot with its isolated test profile. Times below are elapsed real seconds in this run. Use stage names to reproduce. The new eight-track set was still outside Assets at inspection.

## Confirmed in Play Mode

| Elapsed | Stage | Active music observed |
|---|---|---|
| 114.0–178.5 s | Storage, Mini Enemy | Spider_Queen_Rampage on -EnemyManager 0. No second long clip observed. |
| 230.5 s | Bedroom, bedroom.pillows | Pumpkin_Pillow_Party on the Bedroom radio. |
| 246.4 s | Bedroom → Enemy1 - Wait | Both Pumpkin_Pillow_Party and Spider_Queen_Rampage reported playing, unmuted, nonzero volume. A separate break sound played on the debris. |
| 246.6 s | Enemy1 - Wait | Only the fight music remained among long clips. The debris sound ended shortly after. |
| 387.7 s | Living Room, living.chaos | livingroom_bg2_music played on the radio. |
| 400.6 s | Living Room → Enemy2 - Wait | The radio and manager 2 played simultaneously. The enabled action on manager 2 was Calamity_Livingroom. A third source on the debris was a break effect. |
| 400.7 s | Enemy2 - Wait | Radio stopped. Fight song continued. |
| 507.9–540.1 s | Sparring bonus | Last_Piece_Standing_90_2 only. Music stopped before the next radio. |
| 543.5 s | Playroom, playroom.fortress | livingroom_bg2_music on a new Livingroom radio. |
| 557.5–557.6 s | Enemy 3 Stuffs | The radio overlapped manager 3's Calamity_Livingroom2 at accelerated game speed. Only the fight remained after the break effect. |

The bot used stall handling in Enemy2 - Wait and Bonus Round LR. These results do not establish normal completion timing. The Playroom transition was sampled at 3× game speed. Normal time was restored before stopping the diagnostic run during Enemy 3 Stuffs. The bot report is intentionally partial. Finale, dedicated gates, runner, dream and physical headset playback were not live-tested in this run.

The monitor observed source state, not listener output. It sampled approximately every 150 ms initially and then every 35 ms, subject to frame rate. The timestamps bracket the event and do not give an exact overlap duration. Both Bedroom and Living Room handoffs were observed at normal time scale. Other segments were accelerated for test navigation. The first radio and combat speakers are 2D. The Bedroom overlap is brief and has no deliberate volume ramp on either playlist.

## Why this occurs

- Assets/Scripts/Audio/PlaylistPlayer.cs starts a song on enable. Its Next method reuses one speaker. Skipping alone does not create a second music source. Stop halts the speaker and clears its playing flag. OnDisable calls Stop.
- The Bedroom, Livingroom, JACK and PG radio prefabs all have an enabled playlist, an empty original AudioSource clip and a disabled old Music FSM. Their Health → Activate Parts state waits 0.1 game seconds before Destroy Self. This wait keeps the existing radio speaker alive briefly. Do not delete the break wait.
- In 2 Game Scene, the BG Music FSMs on managers 0 and 1 have SendEvent enabled and AudioPlay disabled. The Battle playlist starts separately on enable. Managers 2 and 3 use SendEvent plus PlayMaker AudioPlay, which can use PlayOneShot without setting AudioSource.clip. Their Livingroom_MusicPlayer reference is distinct from Music_Player_Jack. Check which object is active before assuming one global covers both.
- FightMusic.cs on manager 4 handles the bee swarm differently. Its exiting speaker can intentionally fade after the manager is disabled. Check the music level during a fast restart before classifying this as a persistent double song.

## Smallest fix for Claude

1. In the existing fight handoff, stop the outgoing room radio's **PlaylistPlayer.Stop()** before starting either the Battle playlist or a legacy fight AudioPlay. Use the active room's registered radio instances, including JACK if present. Keep the original damage, physics, delayed destroy, drop, radio scratch and combat actions. Do not stop all AudioSources or mute all long clips.
2. Also stop the radio playlist on accepted radio death before Activate Parts so a manual smash goes silent immediately. Keep this idempotent. A late radio spawn during combat must not reclaim music. Check both scene bindings and editor setup scripts when making changes.
3. For Christmas integration, bind each replacement to the current owner. One steady music stream per context. Allow two only during an explicitly bounded transition with a falling outgoing gain and cleanup. The incoming owner must not restore a stale speaker after a retry or exit.
4. The Rooftop_Song reference on Rooftop_Base_Kit belongs to Info → Roof_Start. AdventureFlow.TreeTime uses that speaker and FINISHED to advance the tree defense. Never replace it blindly with an indefinite lobby loop, cut it using a global stop, or let changing music duration change the boss trigger. Verify the actual lobby separately.
5. Recheck normal-speed radio → fight for all rooms. Include the case where the radio is punched, skipped, broken or removed beforehand. Log audio clip, source hierarchy, mute, volume, action and stage. Instrument AudioPlay or use the Audio Profiler for PlayOneShot. Confirm no duplicated score and no lost debris sound.

## Other checks from code, pending live verification

- PicturePuzzle starts its own song while PauseMenu.Hold pauses ordinary listener audio. Preserve this behavior. Test entering and exiting a puzzle beside a playing radio.
- BoxingGate, SparringRound, PaintBeesRound and WhackRound periodically hush long sources. FaceBout also filters by clip length. A source playing only a PlayOneShot can have a null clip and escape these filters. An incoming source can also play until the next scan. Test activity entry and restart, especially if a separate hub loop is added. Prefer direct ownership callbacks over global duration filters.
- FreePlayAside mutes audio under the roots it hides for activities requiring the middle. DreamSession pauses existing 2D long or looping clips on entry. Check sources added later in the visit. DreamGramophone has an intentional crossfade and an optional supporting layer.
- Check all six current gate choices and Back Road independently. Do not introduce a new hub loop underneath an activity if its existing entry path merely suspends the pumpkin timer.
