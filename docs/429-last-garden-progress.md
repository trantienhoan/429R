# The Last Garden: what is in the game, and how to try it

2026-12-28. Plan: [The Last Garden](../plan/game/429-Last-Garden-Direction.md) (the owner's file).
The plan says to build it in order. **Built so far:** heat and water, what the tree leaves you when it saves you, its shield of leaves, and the enemies' first two surprises. The other surprises come later (see the end).
Tested in the Unity Editor only, on a throwaway save. **Nothing here has been in a headset yet.**

## 1. Warm bowls and water for the tree

- Two small stone bowls with a gold flame stand by the north and the south gate, on the courtyard side. The gates' own fire is purple.
- After 3 seconds one snowball rolls through the first bowl by itself. Its drop hops into the roots and the leaves glow. That is the only hint: no text, no menu.
- Throw a snowball through the flame (it only has to pass within 0.65 m). It melts into a big blue drop, which hops to you and waits at chest height, an arm away. On Halloween a pumpkin gives a drop of green sap.
- Either hand can take it. It lives 6 seconds and shivers for the last 2. Too late, and it splashes and does nothing. A throw just before the end still counts for 0.75 s.
- Throw it at the roots, the trunk or the ball in the fork. The tree gets back 6% of its health, 24% at most in one fight.
- The first three drops also open more of the crown: more leaves, small fruits and a soft glow. This works at full health too.
- With nothing left to do the flame burns low, and a ball stays a ball. A fallen tree never comes back.

## 2. When the tree saves you, you stay on the ground

This is your rule. While the tree stands, the giants' blow no longer throws you up: no launch, no launch sound, no landing damage, and the view doesn't shake, not even from the giants' fists. It counts for both giants. If the tree is already gone, everything is as before: thrown up and hurt.

**The leaf shield** shows you why (picked by the owner in chat, 2026-12-28):
- As the tree bends over you, three lines of light run up from its roots. A big see-through clover opens over you, about 2 m from your eyes. A gap between two leaves is in front of you, so you can see the giants.
- It stays over you if you walk. It never turns with your head.
- The first fist that comes down sends a ripple over it, and it gives a little. When the tree breaks, bright cracks open and the pieces fly outward, away from you. After 1.4 s it's all gone.
- It's only a picture with sounds the game already had. It doesn't decide anything: if the tree dies before the blow, the clover fades away, and you are thrown up as before.

## 3. The tree's last fruits

If the tree saved you, its fruits fly up with lines of light. When the last boss's arena stands, 12 ordinary snowballs land around you, in three groups of four. They heal nothing and don't touch the boss's health.
Only once: a second giant, a tree that died before, a new try at the boss or a new run brings none.

## 4. The bud (Christmas only)

The big ball used to be full size on top of the closed branches, one second before they opened. Now it stays a tiny bud, and swells to full size while the branches open round it. The shell cracks 3 seconds later than before (after 14 s instead of 11).
Two old faults went with it: a pause in the menu let the ball fill up at once, and the solid ball could sit up to 17 cm beside the one you see.

## 5. Two surprises by the enemies

Two different ones in one fight, one after the other, never both at once. In Calm (before your first win) only one. They wait until the tree bears fruit: at the game's real speed the first came 50 and 53 seconds into the song, the second at 68 and 70, and all was over by 91 (the song has 117). The second one comes 4 to 7 seconds after the first is over. Nothing new starts in about the last 20 seconds of the song.
Neither adds a bug: the bee comes instead of the next spider at a gate, and the web spider is one of those spiders.

**The thieving bee.** It flies up from a gate, tugs a ripe side fruit off the tree and carries it low towards a gate. Hit it, and the fruit falls down as an ordinary snowball, a hop towards you. Leave it alone, and it's gone with that one fruit. It never takes the big ball or the fruits the tree leaves you.

**The web spider.** It stops in the courtyard, rears up and makes a web between its legs. Hit it now and there's no web. Otherwise it throws the web over a branch with fruits, tied to the floor by threads.
- Swing through the threads, or throw anything at them: the web tears and the fruits come down as snowballs.
- Throw a drop of water at it: the web washes off and the tree gets its usual 6% in the same throw.
- Do nothing: it falls off by itself after 16 seconds.

## 6. Try it

1. In Unity press Play and start a run on a test slot.
2. The quickest way there: a save slot that stands at the rooftop. Or play a run to the end.
3. Plant the seed, wait for the one snowball that rolls through the bowl, then throw one yourself.

**Switches:** `Tools > 429 Game > Adventure > The Last Garden > On or Off: ...`
- All Of It
- Watering The Tree
- The Knight Stays On The Ground
- The Last Gift
- The Tiny Bud (Christmas)
- The Leaf Shield (it needs The Knight Stays On The Ground)
- The Thieving Bee
- The Web Spider

**Numbers:** `Assets/Resources/The Last Garden.asset`. Every number has a tooltip. The shield's colours, how see-through it is and how wide its lines are: `Assets/Materials/Leaf_Shield_Mat.mat`.

## 7. What the tests showed

By script in the Editor, Defence I. The hand and the throws were scripted. Watering and the save by the tree were also checked at Halloween, with the same results.

| Check | Result |
|---|---|
| Drops wait in reach | 0.85 to 0.88 m from the eyes, 1.16 m above the floor, both hands take them |
| Three waters at full health | leaves 170, 238, 306, 374, plus 9 small fruits, no healing |
| Healing | four times 6%, 24% in all, no fifth |
| Time limit | alone it splashes after 6.0 s; a throw just in time lands; later ones do nothing |
| Two drops at once | a third ball stays a ball |
| The song ends | the drop goes, the fight ends at its usual time |
| The tree saves you | 0.00 m moved, 0 damage, saved once, 12 of 12 fruits, 1.9 to 2.5 m from you, all free to take |
| A second giant 0.4 s later | still on the ground, still saved once, still 12 fruits |
| The tree is gone before the blow | thrown up 5.3 m, 240 damage, no fruit |
| The tree dies 1.5 s after the giants come | the same: thrown up, no fruit |
| The leaf shield | starts 3.2 s before the blow, open after 1.5 s; ripples 0.42 to 0.44 s before the tree breaks; gone 1.4 s after. The same near the tree, 5 m away and by a gate, and at Halloween |
| Walking under it (2.2 m/s), a pause in the menu | it follows, at most 0.85 m behind; the pause stops it and it goes on |
| The tree dies with the shield open | it fades in half a second, nothing breaks; thrown up, 240 damage, no fruit |
| A new try at the boss | the fruits are cleared, none come again |
| The bee, left alone | comes instead of the next bug at a gate, tugs for 1.2 s, drops to 1.2 m above the floor and is gone with one fruit 4.6 s later |
| The bee, hit by hand and by a blast | lets go at once, the fruit is a snowball on the floor, free to take |
| The web, torn by a swing and by a thrown ball | off both times, its fruits come down |
| The web, washed off with a drop | off, and the tree gets its 6% (20.7 of 345) in the same throw, at Christmas and at Halloween |
| The web, left alone | falls off by itself after 16 s, nothing is locked |
| The web spider hit as it rears | no web |
| The tree dies or the song ends in the middle of one | bee, fruit and web are gone within 4 s |
| You die while the bee carries | it flies off with it; at Game Over nothing of it is left |
| Both in one fight (Defence I three times, II three times, III once; nobody touches either) | both came in all seven, in either order, never at the same time, at least 5 s between them |
| Before your first win | only one came |
| What the tree loses with both surprises, three fights each (share of its health) | Defence I 27% (24% without them), II 31% (33%), III 40% (38%). The aim: 20 to 35 on II, 30 to 45 on III |
| The bud | 0.22 of its size when the branches start to open, full after 13.6 s, no jump in size |

**Not checked, only a headset can tell:** whether you notice the bee and the web in the middle of a fight, whether you notice the bowls by yourself, whether throwing at the flame and at the roots feels easy, whether 6 seconds are enough while bugs come, whether the shield and its flying pieces feel good close round your head, and how it all runs on the Quest. In the Editor the slowest frame while the 12 fruits landed was 9 to 31 ms in most tests, and once 104 ms. The arena's own start takes 38 to 59 ms.

## 8. Not built yet

From the owner's plan, in its order:
1. **The other surprises:** a cockroach with a shield that warns, then charges in a line, a fat snowman that rolls in spider barrels, a snowman whose snowballs you can catch.
