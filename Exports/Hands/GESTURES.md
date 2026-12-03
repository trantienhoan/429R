# Hand controller gestures and buttons (checked 2026-12-03)

Picture: `current_poses_right.png` (the 4 poses as they are in the game now). Both hands work the same unless said.
No PlayMaker FSM reads a controller button; everything below is C# or the XR Interaction Toolkit.

## The 4 hand poses

| Pose | Buttons | Empty hand | Holding something |
|---|---|---|---|
| Open | nothing | nothing | - |
| Index curls | trigger only | **Palm charge** (2026-12-03): charges over 2 s; let go (or close a fist) and it stays 3 s: the next hit (any hand) does up to x2 and stuns up to 1.5 s. Also clicks menus and notices when pointing at them; stops far grabs | uses the item: fires the Skull Gun / boong guns, hammers' Fire, grows the Knight's Sword / Shield, ... |
| Index points | grip only | grabs what is near, or pulls things from afar when pointing at them; with nothing to grab: **Finger light** (2026-12-03): the fingertip lights at 0.4 s (lights boongs); fully charged at 1.5 s it paints a glowing shape in the air (3 s); punch the shape and it flies as one piece | holds it (the hand shows the full fist) |
| Fist | grip + trigger | punches (gloves = full power, bare fist a little), flying jab / swing / uppercut / double punch (Fist Size), gloves pop on, Hot Hands | - |

## Gestures (moves, not buttons)

| Gesture | What it does |
|---|---|
| Fist punch (fist moving 1 m/s or more) | damage, push, impact burst |
| Fast straight / sideways / upward punch | flying jab / swing / uppercut (unlocked by Fist Size) |
| Many hits with one hand | Hot Hands (red hot, more damage, Swollen Hand at Fist Size 6) |
| Both fists up in front of the face | Guard Shield |
| Arms wide, then fists hit in the middle, twice | opens the Level Up menu (user rule, kept as it is) |
| Fist through a pop-up / notice | shatters it (closes it) |
| Both fists together, low at the chest | Ball Valley charge (gate 3 only) |
| Hold X + swing the arms | arm-swing walk (pause menu: hold X / no button / off) |
| Let go while moving | throw (Throw Power) |
| Grip a weapon with both hands | two-handed weapons |

## Buttons and sticks

| Control | Does |
|---|---|
| Left stick | walk |
| Right stick | turn; push forward = teleport aim |
| Left X (hold) | arm-swing walk |
| Left Y (hold) | wrist inventory |
| Left menu (three lines) | pause menu |
| Right A | pause menu |
| Right B (hold) | candy shop on the right hand |
| Both triggers | menu clicks, notice Continue, hold-to-confirm (both triggers = twice as fast) |
| Left / right stick click | **free** (only an unused XR toolkit "scale" setting) |

## Ideas offered for the two idle poses (first built: Fairy Finger + Fairy Light; then replaced the same day by the user's own design above)

Grip only (index points), empty hand:
1. **Fairy Finger**: flick the pointing hand forward and a small green light dart flies from the fingertip
   (the Magic Bow's light arrow, already built): weak, about 1.5 s between shots.
2. **Point to Mark**: point at an enemy for half a second and it gets a green ring; your flying punches and throws
   curve toward it until it dies.
3. **Candy Magnet**: point at candy or coins on the floor and they float to you.

Trigger only (index curls), empty hand:
1. **Fairy Light**: a small green glow in the palm while held, for the dark rooms and the dark hallway.
2. **Finger Flick**: curl the index near a small bug (spider, cockroach, flying slime) and it gets flicked away;
   also flicks off a cockroach clinging to your face.
3. **Charge Up**: hold it about 1 s (the hand glows), then close the grip into a fist: that first punch is charged
   (double damage, bigger impact).
