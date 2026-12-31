# Castle test: door

2026-12-31 17:38, Unity Editor, no headset, theme Christmas, castle on.

| | What | Measured |
|---|---|---|
| pass | the test player can't die | health kept at 1000 |
| pass | the castle stands and Storage is awake | MiniBR_MagicTable, road castle, 6.0 s from the rooftop |
| pass | both rooms fit together | 0 problems |
| pass | the game knows where the room is | Storage's middle at 0.0, 0.0 |
| pass | the castle is laid over the game's flow | 32 changes, 0 problems |
| pass | no fight: the room's light is its own | FFEDAD, red 0.0 |
| pass | every castle door has a frame on both sides | Storage's 2, 1.34 m wide inside, the hallway's other 2, 1.34 m wide inside, the Bedroom's way out 2, 1.34 m wide inside |
| pass | locked: walking into it 1.5 s | head stopped 0.35 m before it |
| pass | locked: teleport lines into the next room are stopped by the door | 3 of 3 lines |
| pass | locked: a bat thrown at the seam 3 times at 12 m/s | still locked, it rang 3 times, the bat got to -0.23 m |
| pass | Storage's fight begins | Mini Enemy |
| pass | the bugs come and the fight song plays: the light is red | AF170E after 1.0 s, song 09-Last-Stand, 1 light of the fight red too |
| pass | it breathes slowly: far below 3 flashes a second | 0.5 a second, between 0.65 and 1.00 of its red |
| pass | the fight won: the room's own light is back | FFEDAD |
| pass | objective done, piece shown: the door is still locked | Locked, unlocked 0 times |
| pass | piece picked up: unlocked once, paid once | pieces 1, unlocked 1, paid 1, Castle Door - Storage |
| pass | the same piece signalled 2 more times, the room done 2 more times | pieces 1, unlocked 1, paid 1, still in Storage |
| pass | bugs still alive in Storage as the player leaves | 3 (were 3) |
| pass | a sword in one hand, a pan in the other | Weapon_Wooden_Sword(Clone), Weapon_Frying_Pan(Clone) |
| pass | hands full: it opens by walking up to it | open 1.1 s after setting off, 2.6 m away |
| pass | the open doorway is clear, 1.2 m wide and 2.3 m high | 0 things in it |
| pass | standing on the threshold 1.5 s | at -0.04 m, open, began to close 0 times |
| | trace | 0.4/1.4/-0.53 v5.1, 0.4/1.4/-0.29 v4.2, 0.4/1.4/-0.01 v4.2, 0.5/1.3/0.17 v4.3, 0.5/1.2/0.44 v4.5, 0.5/1.1/0.66 v4.4, 0.5/1.0/0.88 v4.7, 0.5/0.8/1.09 v5.0, 0.5/0.6/1.30 v5.3, 0.5/0.4/1.49 v3.2, 0.7/0.4/1.64 v3.4, 0.8/0.3/1.74 v3.6 |
| | the bat's flight | kinematic False, as far as 2.2 m, held False |
| pass | a bat thrown through the open door | lands 2.2 m past it, nothing closes, still in Storage |
| pass | hands and weapons 0.75 m through, head still in Storage | began to close 0 times |
| pass | turning back while it closes | it opened again (1x), hand-overs 0, still in Storage |
| pass | back in Storage: free to walk | 0.8 m from the door |
| | what stopped the walk back | body radius 0.12, height 1.00, foot 0.08, on True, 0.71 m to go: M_IK.R (Default, kinematic, 0.00 m, y 0.00 to 0.29); M_IK.L (Default, kinematic, 0.00 m, y -0.10 to 0.19); Spider_Small(Clone) (Default, kinematic, 0.04 m, y -0.04 to 0.24); M_IK.R (Default, kinematic, 0.07 m, y 0.00 to 0.17) |
| | things eased out of the walkway | 10 |
| pass | into the hallway: Storage's door shuts behind the player, nothing else yet | shut 1.1 s after walking through, hand-overs 0, the next door Locked |
| pass | a hammer left in the door's way | pushed out 0x, to 0.40 m from the middle |
| pass | Storage's bug maker is off | off |
| pass | the hallway: its wall lanterns light ahead | 2 of 3, 9.7 m from door to door |
| pass | the hallway is shut all round: walls, roof and floor | no gap |
| pass | Storage's door is sealed: walking back into it 1 s, and a teleport line back | Sealed, stopped 0.35 m from it, the line ends at Seal |
| pass | the last lantern lights before the player, the first goes out behind | 3 lit so far, 2 burn |
| pass | nearing the next room: Storage is out, once | 5.5 m before the Bedroom's door, hand-overs 1 |
| pass | the player doesn't notice the castle's move | the castle moved 18.4 m, the player 4 cm in the hallway in that frame (a step) |
| pass | both hands still hold the same two things | sword True, pan True |
| pass | nothing in the hands jumped | 0.4 cm at most in the frame of the move and the next, over the frame's own walk that a held thing is always behind. In the 20 frames after them it's 1.3 cm (the walk's own swing), before the move up to 21.6 cm |
| | the first frames after the move | 0: sword 1.2 pan 3.2 hand 0.0 cm, 15 ms; 1: sword 4.3 pan 6.4 hand 0.0 cm, 30 ms; 2: sword 2.6 pan 4.7 hand 0.0 cm, 17 ms; 3: sword 2.9 pan 5.0 hand 0.0 cm, 19 ms; 4: sword 4.3 pan 6.4 hand 0.0 cm, 26 ms; 5: sword 1.8 pan 3.9 hand 0.0 cm, 13 ms; 6: sword 1.8 pan 3.9 hand 0.0 cm, 14 ms; 7: sword 2.0 pan 4.1 hand 0.0 cm, 17 ms |
| | the longest frame while walking before it | 19 ms |
| | the hat table's own thump shakes the play area | 0.0 cm at most |
| | the furthest a held thing was from its place on the way | 7.9 cm, the sword, frame 245 of 264 |
| | the work: the move, the longest frame of the waking, the longest frame of all | 12.4 ms, 2.4 ms, 30 ms; over 60 ms:  |
| pass | the bat thrown ahead is in the hallway still | 2.2 m past Storage's door |
| pass | no bug of Storage is awake | 0 |
| pass | Storage's things are taken away while the player is in the hallway | 68 things that can be hit, 0 left 0.3 s after the move |
| pass | the Bedroom is out and has begun, and its door opens | Castle - Bedroom, Inside 0.07 s after the move, open 2.5 s after it |
| pass | seen from the hallway the Bedroom is empty, and waits | 0 things, Castle - Bedroom, Inside |
| pass | in the Bedroom: its door shuts behind the player, the hallway is gone | shut 1.1 s after walking through, Sealed, Pumpkin_5 |
| pass | what was left lying in the hallway goes with it | the bat is gone |
| pass | both hands still full | sword True, pan True |
| pass | the Bedroom is empty, and the runner head comes first | Pumpkin_5(Clone), 3.8 m from the player; besides it nothing |
| pass | the hat table waits for it | after 2.5 s it's at (0.00, -0.01, 0.00), Pumpkin_5 |
| pass | the game knows where the room is | the Bedroom's middle at 0.0, 0.0 |
| pass | walking up to it counts | health 3 to 2 after 1.0 s |
| pass | the runner head is broken: the hat table comes | BR_Magic_Table 3.1 s after the hit |
| pass | both hands full all the while | sword True, pan True |
| pass | then the hats are on the table, and still no furniture | 1.5 s after the table began (the old road: 7.5 s); besides it nothing |
| pass | sealed: walking back into it 1.2 s | Sealed, stopped 0.35 m from it |
| pass | sealed: a teleport line back is stopped by the door | Seal |
| pass | let go in the Bedroom: they lie there | 7 handed back out of the shut door, pan kinematic False, speed 0.0, touching Cube/Cube/Ground; sword (-3.45, 0.08, -2.50), pan (-3.32, 0.02, -1.93), the player (-1.90, 1.39, -3.05) |
| pass | one bat in two hands through a move of 9.4 m | both hands before True, after True, moved 0.0 cm, turned 0.0 degrees |
| pass | no errors in the console | 0 |

57 passed, 0 failed, 64 s.
