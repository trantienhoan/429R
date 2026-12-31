# Castle test: secret

2026-12-31 17:39, Unity Editor, no headset, theme Christmas, castle on.

| | What | Measured |
|---|---|---|
| pass | the test player can't die | health kept at 1000 |
| pass | a run that goes on in the Bedroom: awake, the door behind sealed, no hallway | Pumpkin_5, bedroom, Sealed |
| pass | the Bedroom is empty, and the runner head comes first | Bad_Pumpkin_5, 0.0 m from the player; besides it nothing |
| pass | the hat table waits for it | after 2.5 s it's at (-2.42, -0.01, 3.13), Pumpkin_5 |
| pass | the game knows where the room is | the Bedroom's middle at 0.0, 0.0 |
| pass | walking up to it counts | health 1 to 0 after 1.3 s |
| pass | the runner head is broken: the hat table comes | BR_Magic_Table 0.0 s after the hit |
| pass | the Bedroom has its secret door | Chained_Door |
| pass | before the piece: a hit of 400 doesn't open it | health 300 to 300, latched True |
| pass | no fight: the room's light is its own | FFEDAD, red 0.0 |
| pass | the Bedroom's fight begins | Enemy1 - Wait |
| pass | the bugs come and the fight song plays: the light is red | AF170E after 1.0 s, song 09-Last-Stand, 1 light of the fight red too |
| pass | it breathes slowly: far below 3 flashes a second | 0.5 a second, between 0.65 and 1.00 of its red |
| pass | bugs are made in the Bedroom only | 9, the furthest 2.8 m from its middle |
| pass | the fight won: the room's own light is back | FFEDAD |
| pass | the second piece shown: the way out is still locked | Locked |
| pass | picked up: the next door unlocks, once | Unlocked, unlocked 1, paid 1 |
| pass | and the secret's latch is off | latched False |
| pass | now the secret door breaks | open True |
| | things eased out of the secret's opening | 10 |
| pass | walking into the secret | head at z 5.4, Castle Door - Bedroom, the Bedroom is still the room |
| pass | its prize, once: noted in the run | seed, settled True |
| pass | the secret counts for nothing on the way | pieces 1, unlocked 1 |
| pass | and back into the Bedroom by the same opening | head at z 2.8 |
| pass | out by the next door: the Adventure goes on from here | Clean Enemy 1, head 1.3 m through, Open |
| pass | there is a floor under the player | Cube |
| | the states after it (the player stands still) | Clean Enemy 1 > Green Path Out - Bedroom |
| pass | no errors in the console | 0 |

26 passed, 0 failed, 57 s.
