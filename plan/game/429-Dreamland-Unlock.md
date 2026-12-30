# Dreamland | Play all three gates first

29 December 2026 · Claude implementation brief. Supersedes the early entrance in the original Dreamland plan. Only change access and related feedback. Leave island content alone.

## Player experience

Keep Dreamland a surprise. Before qualification there is no bridge, sleeper, moon, snoring, locked card or quest prompt. Finish one real round in each distinct gate, in any order, across runs on the same save. A loss counts. No medals, purchases beyond normal gate access, extra boss wins, or clearing every activity. Once earned it stays through death, Re-Dream and later runs.

| Gate | Any one qualifies |
|---|---|
| 1 | Archery, Infinity Hammer, Knight's Arsenal or The Last Tower |
| 2 | Boxing Arena or Fight Club |
| 3 | Ball Valley or Snow Bowling |

After the third result append a single line once, “A sleeping friend awaits on the rooftop.” Keep AGAIN, OTHER GAMES and HOME. Never teleport automatically. On the next quiet rooftop use the existing 1.5 second delay, snoring sleeper and moon charm. The Fairy card can appear with the entrance. No new sound, popup, or scene.

## Implementation order

1. In Assets/Scripts/Dreamland/DreamSettings.cs add a serialized requireAllGates defaulting true. Explicitly enable in Assets/Resources/Dreamland/Dreamland Settings.asset and preserve through editor regeneration. Keep Availability.Everyone and existing Off / EditorOnly restrictions. Turning the requirement off later restores normal access without destroying progress. Keep recording visits independently.
2. In Assets/Scripts/Adventure/FreePlay.cs capture a natural finish before the stop/Endless Home special case. Only credit a successfully started live activity that reached its real gameplay end. Audit the eight modes for end flags including failures and cancelled setup. In ClubGames.cs expose the existing Done predicate for boxing if needed. Boxing Arena Scored requires a win, so using score, medals or coins would discard losses. Never count opening the picker, taking a weapon, stopping early, training, failed setup, an aborted round routed through Results, or any unrelated mode. Use a whitelist of the shipped activity kinds and validate Which.gate in 1..3. No dependency on localized titles.
3. Store three bits on the current save, e.g. dreamGateMask in Assets/Scripts/Save/SaveManager.cs. OR 1 << (gate - 1) once per qualifying finish. All three means (mask & 7) == 7. Persist with the existing save pipeline on change, before switching slots or quitting. Verify Free Play saves cannot overwrite Adventure location, HP or inventory with temporary state. If unsafe use a dedicated per-slot record in FreePlayBests with its existing write and delete lifecycle instead. Never maintain two authorities. Clear runtime state on unload/reset. Never use global PlayerPrefs or fallback slot 1.
4. Existing slots only, once per slot with a persisted migration marker. FreePlayBests.cs stores FreePlay.json by slot. Note calls RememberLast even for unscored results. Use LastAt(gate) matching a known eligible activity in that gate as historical evidence, plus eligible exact BestKey or id + colon variants with plays > 0. Exclude metadata, obsolete challenges and other slots. Historical unscored results may be ambiguous, favor the returning player when an eligible last result exists. Don't infer progress from owning a gate, aggregate coins or DreamSession.Visits. Wait for the correct slot's records to load. New/reset slots start at zero and never import stale records.
5. In Assets/Scripts/Dreamland/DreamSession.cs use one eligibility predicate for Update, OpenEntrance, HasFairyCard and WhyNot (TryEnter calls it). Require a valid loaded slot and resumed checkpoint. While locked reset idleSince and remove stale entrance via existing cleanup. Before spawning, also exclude Free Play including Results/Leaving and stage practice. Keep existing safety checks, fades and return path unchanged. Do not block leaving the island. Check Assets/Scripts/Story/StoryFairyBoard.cs refreshes its mask and selection on unlock and slot change. Check hand and ray interaction in DreamEntrance.cs. Hiding only the card leaves the moon usable.
6. Update the original Dreamland plan and progress note when verified. Keep changes independent of bow, armor, gate rewards and other concurrent work.

## Acceptance tests

- Fresh slot wait 10 s, try direct entry. No entrance, card or teleport. Repeat after three rounds in Gate 1 and after two distinct gates.
- Test all six orders, including a loss in Boxing Arena and a zero-point timed round. Exit at setup and mid-round without credit. Confirm a legitimate tower defeat counts. Test repeated results, AGAIN and OTHER GAMES without duplicate reveal.
- Finish gate three, stay in Results, then HOME. No early entrance or forced travel. Verify the 1.5 s delay, moon touch, ray, Fairy card, return position and unchanged Adventure progress.
- Restart immediately after a qualifying result. Verify 1/3, 2/3 and 3/3 persist. Switch unlocked A to fresh B and back. Delete/recreate B. Test legacy records with partial, complete and missing data. Test both themes, settings bypass and Availability.Off.
- Report actual tested outcomes, old-save limitations and any untested headset checks. Use disposable test saves.

## Built 29 December 2026

In the game, tested in the Editor on a throwaway save. Not in a headset, not in a build.

**How it works now**
- A gate counts once a round there ran to its own end: the whole minute in Archery, Infinity Hammer and Knight's Arsenal, the tower gone (or cashed out between two waves), a boxing match won or lost, Ball Valley's holes met or its balls in, three rounds of Snow Bowling.
- The three marks are kept per save slot in `FreePlay.json`, next to the gate records. The main save is held shut while a gate game runs, so the second choice in step 3 was the safe one. There is only this one record.
- One question, `DreamSession.Locked`, answers for the sleeper, the moon, the Fairy's card and going in. A visit that's already on is never cut short.
- The line comes once, on the results of the round that completes the three. Since [GPT's review](429-Gloves-and-Dreamland-Review.md) it is gold and says "Find the little moon on the rooftop." instead of the sentence in step 3 (GPT wrote "glowing", the owner chose "little": a big moon hangs in the sky). AGAIN, OTHER GAMES and HOME stay.
- Switch: `Resources/Dreamland/Dreamland Settings`, **Require All Gates**.

| Tested | Result |
|---|---|
| Fresh slot, 10 s wait, straight in | nothing there, no card, refused, not moved |
| Three rounds in gate 1 only; then two gates | still 1 of 3 and 2 of 3, nothing there |
| All six orders of the gates, each of the eight games at least once | the third result opens it every time |
| Lost Boxing Arena, zero-point minute, fallen tower, holes met | count |
| Left at setup (Archery, Boxing Arena, Snow Bowling), left in the middle, DONE before the minute was over | don't count |
| Staying on the results, AGAIN, OTHER GAMES | no sleeper meanwhile, the line isn't said again |
| HOME | nobody is taken anywhere; the sleeper after 1.6 to 1.8 s |
| In by the moon (its touch called by the test, and a ray press) and by the Fairy's card | works; by the moon, back at the same spot with the Adventure save the same |
| Game closed right after 1, 2 and 3 of 3 | kept each time; at 3 of 3 the sleeper is there after the start |
| Unlocked slot, fresh slot, and back | each keeps its own |
| Slot deleted and made again | starts from nothing |
| Old records: some, all, none | 1 of 3, open at once, nothing. Retired games and other slots are ignored |
| Half a file on disk | locked while it can't be read, and not written over by looking |
| Require All Gates off, then on | open, then shut again; the marks stay |
| Availability Off | no session, no sleeper, no card, no line |
| Practice stage on | nothing comes up |
| Halloween, the whole project switched over for the test and put back byte for byte | the third gate, the line, home from all three gates, the sleeper and going in work the same; no snow, the cracked stone |
| The Last Tower: CASH OUT between two waves, or "stop after this wave" | count |
| The Last Tower left in a wave or between two waves | doesn't count, nothing noted |
| Dying for good, and Re-Dream, once it's open | stays open, its file isn't touched |
| A hand moved from the hip to the moon | goes in after 0.4 s; home again, it doesn't go in by itself |

**Know this**
- **Old saves:** the old records don't say whether a round was stopped early. If the last game at a gate was one of the eight, it counts, in the player's favour. Winning a gate long ago in a retired challenge doesn't.
- **The Steam demo:** its circles lead to the demo's end, not into a gate. So nobody can earn Dreamland there. Before this it could be visited in the demo. A first start copies save slots between the demo, "Local" and the full game, but never the gate marks. Only a finished record inside the demo's own folder opens it, or one in "Local" when both games run without Steam.
- **Coming home:** the moon is 12 m (gate 1), 14 m (gate 2) and 17 m (gate 3) away and always behind the player or at their side, 96, 123 and 169 degrees off. The snore reaches 6 m, so it isn't heard there.
- **Ball Valley, Peaceful:** counts when all six balls are in, and only balls the player hit count as in, as before.
- **A bot played these rounds.** It started real games and let them run out at high speed. No person has played three gates in a row yet.
- **Left for the headset:** whether the player notices the sleeper by themselves, the moon with real hands, and the line's size on the board.
