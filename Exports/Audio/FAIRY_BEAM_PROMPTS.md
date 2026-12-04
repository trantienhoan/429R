# The two-hand beam's sounds: ElevenLabs prompts (2026-12-04)

User: "make the beam sound flashier too", then "create prompt to create sound in elevenlab later".

The beam (palms together, trigger only on both hands, open both to fire) has its own sounds now. The files in
`Assets/Audio/SFX/` named below are **stand-ins made by code** (numpy, like the Magic Bow's): they work in the game
today. Make the real ones in ElevenLabs with these prompts, save them **over the same file names** (`.wav`; same name,
same folder) and the game uses them at once. No code or scene change.

**How:** ElevenLabs > Sound Effects. Set the Duration below (not Auto). Prompt Influence about 0.5 (higher = closer to
the words, lower = more variety). For a loop, switch **Loop** on if your version has it; if not, make it a little
longer and say "the loop clicks", I'll cut it to loop. Make 3-4 takes of each and keep the best.
Style for all of them: the green Fairy's magic (bright, sparkly, a bit cartoon), not sci-fi lasers or guns. Dry, close,
no music, no voices.

| File | Kind | Length | When it plays | Prompt |
|---|---|---|---|---|
| `fairy_beam_charge_loop` | **loop** | 2 s | while the ball charges between the palms (the game raises its pitch and volume as it fills, from a whisper to bright) | Soft magical energy humming, a warm glowing hum with gentle sparkling shimmer and airy chimes, steady and even, fairy magic gathering power, seamless loop |
| `fairy_beam_full_loop` | **loop** | 2 s | while it's fully charged (gets louder and faster in overdrive) | Crackling magical energy at full power, a deep pulsing heartbeat throb with bright electric crackles and fizzing sparkles, unstable glowing orb ready to burst, seamless loop |
| `fairy_beam_pop` | one-shot | 1 s | the moment it's fully charged (and again in overdrive) | Bright magical power-up burst, a soft deep thump with an explosion of twinkling sparkles and chimes, fairy magic fully charged |
| `fairy_beam_fire` | one-shot | 1.5 s | the beam fires | Powerful magical beam blast, a deep booming whoosh launching a bright rushing energy stream with sparkles sweeping upward, fairy magic released |
| `fairy_beam_loop` | **loop** | 2 s | while the beam shines (louder and deeper the more it was charged) | Continuous powerful magical energy beam, a rich buzzing roar with sizzling sparkly crackle and a shimmering bright hum, steady stream of glowing fairy energy, seamless loop |
| `fairy_beam_zap_1` | one-shot | 0.3 s | where the beam hits, on every damage tick (5 a second, picked at random) | Short sharp magical electric zap with a sparkly crackle, quick snap |
| `fairy_beam_zap_2` | one-shot | 0.3 s | (same, a second take) | Quick fizzing magic zap hitting a target, short crackle and sparkle |
| `fairy_beam_zap_3` | one-shot | 0.3 s | (same, a third take) | Tiny electric magic spark burst, crisp crackle, very short |
| `fairy_beam_end` | one-shot | 1 s | the beam dies away (time's up, or the hands come apart) | Magical energy beam powering down, a falling whoosh fading out with the last sparkles dying away |

Tips:
- The zaps play 5 times a second: keep them **very short** with a sharp start (cut any silence at the start).
- The loops must start and end on the same sound (no fade-in, no fade-out).
- If a sound comes out too much like a laser gun, add "fairy, magical, sparkly, not sci-fi" to the prompt.

The chime when it's full (`A_magical_glowing`) stays as it is.
