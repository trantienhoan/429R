# Castle test: extra

2026-12-31 17:44, Unity Editor, no headset, theme Christmas, castle on.

| | What | Measured |
|---|---|---|
| pass | the test player can't die | health kept at 1000 |
| pass | the castle stands and Storage is awake | MiniBR_MagicTable, road castle, 6.0 s from the rooftop |
| pass | both rooms fit together | 0 problems |
| pass | the game knows where the room is | Storage's middle at 0.0, 0.0 |
| pass | the castle is laid over the game's flow | 32 changes, 0 problems |
| pass | locked: two blasts of 200 half a metre before it | Locked, unlocked 0 times |
| pass | Storage's piece is shown | Seed_Shield(Clone) |
| pass | the piece vanishes before it's taken: its chest is back, the door still locked | back after 2.7 s, 1x, Locked |
| pass | that one taken: unlocked and paid once, no third one | pieces 1, unlocked 1, paid 1, brought back 1x |
| pass | the hallway behind the open door can be teleported to | Cube of Floor To Stand On |
| pass | the Bedroom behind its locked door can't | Ground, Locked |
| pass | a teleport into the hallway: Storage's door shuts, nothing else yet | Sealed, hand-overs 0, storage, the next door Locked, 1.3 m in |
| pass | a bug that got into the hallway first is gone as the door shuts | there was none |
| pass | a teleport to the hallway's end: Storage is out and the Bedroom starts, once | hand-overs 1, bedroom, 0.04 s of work |
| pass | a teleport through the next door: it shuts too, and the hallway is gone | Sealed, head 1.3 m past it |
| pass | a bug of Storage hit after that: nothing comes of it | it was gone already, paid 1, Pumpkin_5, 0 bugs awake |
| pass | the Bedroom is empty, and the runner head comes first | Pumpkin_5(Clone), 3.6 m from the player; besides it nothing |
| pass | the hat table waits for it | after 2.5 s it's at (0.00, -0.01, 0.00), Pumpkin_5 |
| pass | the game knows where the room is | the Bedroom's middle at 0.0, 0.0 |
| pass | walking up to it counts | health 3 to 2 after 1.0 s |
| pass | the runner head is broken: the hat table comes | BR_Magic_Table 3.1 s after the hit |
| pass | time stopped for 1 s while the table comes up: the same two hats | 2 hats, bedroom.midnight,bedroom.pillows |
| | frames over 80 ms while the room is built | 162 ms at 5.3 s in Run BR_Stuffs |
| pass | one hopping head at a time in the Bedroom | 1 at most, Hat_Green(Clone) lifted, bedroom.midnight, HideAndSeek |
| pass | the head 2.4 m behind the west wall comes back by itself | in after 0.3 s, at (0.88, -0.01, -1.45) |
| pass | hits of 9999 on the head: found and broken, and the fight begins once | 1 hits, began 1x, now Enemy1 - Wait |
| pass | no errors in the console | 0 |

26 passed, 0 failed, 70 s.
