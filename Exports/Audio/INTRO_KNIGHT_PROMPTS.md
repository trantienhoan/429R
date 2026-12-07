# The intro Knight's 3 lines: ElevenLabs prompts (2026-12-07)

User: "create prompt in elevenlab to create and replace the few voice line of that Knight" (same words, new voice).

**DONE 2026-12-07:** the user's takes are in the game (the 3 .wav files below, 2.44 / 2.44 / 2.40 s, levelled; line 1
now starts at 1.0 s). The mp3 takes are kept in `Exports/Audio/Intro_Knight_Takes/`. Details: NOTES_Next_Time.md.
These are the red Knight in the opening: he slaps you awake, says his lines, then charges the giant pumpkin with his
dieu cay. Today the 3 lines are your own recordings (2026-11-04). Your originals are backed up in
`K:/WORK_2026/08_04/_claude/backups/intro_knight_voice_2026-12-07/`.

## The voice (Voice Design, the same voice for all 3)

ElevenLabs > Voices > Voice Design, this text:

> An adult man voicing a small, brave cartoon knight in a fantasy video game. Big warm chest voice, a little gruff and
> rough, loud and full of energy, a friendly battle-worn buddy in a hurry. Clear English. Studio quality, close to the
> microphone, no reverb.

Save it (e.g. "Intro Knight"). Then Text to Speech with that voice, model **Eleven v3**, Stability **Creative** (or
Natural if it overacts). The words in [brackets] are v3 delivery tags. Make 3-4 takes of each line and keep the best.

Want a Vietnamese touch? Add "with a light Vietnamese accent" after "Clear English" (one voice for all 3 lines).
Voice Design blocked? Plainer: "Male voice actor in his thirties, deep warm cartoon hero voice, gruff, loud and
energetic, clear English, studio quality, no reverb." Or pick a ready-made Voice Library voice (search "knight",
"warrior" or "cartoon hero").

## The lines

| File (replace) | Line (type this) | Delivery / when | Length |
|---|---|---|---|
| `hey_hey_hurry_up` | [urgent, shouting over a loud battle] Hey! ... Hey! ... Hurry up! | In the black before your eyes open. Calling a friend who's knocked out, a bit fed up. The 3 slaps land at 3.0, 4.4 and 5.8 s after it starts. Today: "Hey" 1.1 s, "Hey" 2.2 s, "Hurry up" 3.2 s. | 2.5-4 s (line 2 starts at 6.0 s) |
| `oh_good_you_are_here` | [relieved, warm, a short laugh] Oh good, you are here! | Your eyes are open after the last slap; he's standing over you. Plays at 6.0 s. | 2.4 s at most |
| `let_us_go_we_need_your_hands` | [fired up, battle cry] Let us go! We need your hands! | He turns round and charges the giant pumpkin. Plays at 8.45 s; he runs as soon as it ends. | about 2.1 s (each 0.1 s longer = he runs 0.1 s later) |

The "..." in line 1 makes v3 leave a gap between the words, like today's take (a "Hey" about every second). If a take
comes out longer than the length above, keep it anyway: I can trim the silence or move the next line a little.

## Where they go

Today's files, played by Resources/Opening_Battle > Opening Cutscene > Voice Lines (in this order, at 0 / 6 / 8.45 s):
- `Assets/Audio/SFX/hey_hey_hurry_up.wav`
- `Assets/Audio/SFX/oh_good_you_are_here.wav`
- `Assets/Audio/SFX/let_us_go_we_need_your_hands.wav`

Easiest: download the takes (mp3 is fine), put them anywhere in `Assets/Audio/SFX/` or `Exports/Audio/` with these 3
names, and say "the Knight's voice is in". I'll turn them into .wav over the old files (same names, so nothing in
Unity needs re-linking), check each length against the slaps and the run, trim lead silence, level them like today's
(they play at full loudness on both ears, over the battle), and play the opening to check.
