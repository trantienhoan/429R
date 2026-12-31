# Castle test: hats

2026-12-31 17:41, Unity Editor, no headset, theme Christmas, castle on.

| | What | Measured |
|---|---|---|
| pass | the test player can't die | health kept at 1000 |
| pass | a run that goes on in the Bedroom: awake, the door behind sealed, no hallway | Pumpkin_5, bedroom, Sealed |
| pass | the Bedroom is empty, and the runner head comes first | Pumpkin_5(Clone), 3.5 m from the player; besides it nothing |
| pass | the hat table waits for it | after 2.5 s it's at (-3.16, -0.01, -1.42), Pumpkin_5 |
| pass | the game knows where the room is | the Bedroom's middle at 0.0, 0.0 |
| pass | walking up to it counts | health 3 to 2 after 1.0 s |
| pass | the runner head is broken: the hat table comes | BR_Magic_Table 3.1 s after the hit |
| pass | two hats on the table | 2 (bedroom.midnight,bedroom.pillows), 1.5 s after the room woke |
| pass | the pan laid against a hat slowly | picked 0 |
| pass | both hands full: a tap with the pan | picked 1: Hat_Blue tapped with Weapon_Frying_Pan(Clone) |
| | frames over 80 ms while the room is built | none |
| pass | a second tap right after changes nothing | picked 1, the room began 1x: Smoke Wait 2 > Run BR_Stuffs |
| pass | the tapped hat's room is the one that comes | bedroom.pillows (offered bedroom.midnight,bedroom.pillows), PillowFight |
| pass | both hands still hold their things | True, True |
| pass | the furniture came with the hat | 6 of 6 big pieces, 28 kinds of things in the room |
| pass | none of it stands in the player | the player is at 0.0, -0.7 |
| pass | no furniture stands before the way out (1.8 m wide, 1.3 m deep) | 0 things |
| | rolled to the sealed door behind | nothing |
| pass | no errors in the console | 0 |

17 passed, 0 failed, 27 s.
