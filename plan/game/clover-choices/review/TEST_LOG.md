> Reference copy • [Open current project source](../../../../docs/clover-choices/review/TEST_LOG.md). If the files differ, use the current source.

# Clover choices: test log (2026-12-24, second PC)

Plan: `../429-Knight-UI.md`. Nothing was tried in a headset. All Play runs used a throwaway save.

**Old look back:** Tools > 429 Game > Clover Knight > Boards And Level Up In Clover (untick it before Play). It is `on` in `Assets/Resources/Clover Look.asset`.

## Pictures
- 01 to 12: real game views from Play, no headset. "Before" is the same build with the switch off.
- 13 and 14: Editor renders of the boards and room signs not opened in Play.

## Passed
| Check | Result |
|---|---|
| Compile | 0 errors (game and Editor scripts) |
| Console in Play | no new errors |
| Aim at every button, candy board | 75 of 75 points hit the card |
| Aim, Level Up with bonus rows and arrow | 250 of 250 |
| Aim, gate picker, both games pages, bonus, Gate Won, results, side board, Last Seed | all points hit; no words outside their box |
| Two hands on one card | stays lit until both leave |
| Double press, or two cards at once | one power only |
| Press in the board's first moment | not counted |
| NOT YET (shut off) | press refused |
| LEAVE 3? | second press at once: not counted; after 6 s: back to RETURN HOME; asked again and pressed: leaves |
| Pause over a board | hidden, press refused; back after resume |
| Each + in Level Up | spends one point of its own kind; 10 / 10 shows MAX and a star |
| Lifting the green hat | only its room was saved; the other sign went |
| One hat left, prize paid | one sign, no candy line |
| Signs in the way of hands | no buttons, nothing to hit |
| HEAL on the Last Seed | goes dim; the plant card moved 0.000 |
| Stop, start, load | power, settled offers, level and spent point the same |
| Level Up opened 10 times | 26 frames and 166 objects before and after |
| Boards opened and closed 4 times | 416 materials, 24 canvases, 11820 objects before and after |
| Switch off, then Play | no Clover pieces on Level Up |
| Left and right eye | no overlap or clipping seen |

## Speed (candy board, same view, Editor)
| | Old | New |
|---|---|---|
| Draw calls | 61 | 61 |
| SetPass calls | 31 | 30 |
| Vertices | 73 949 | 74 843 |
| Memory per frame | same as with no board | same as with no board |
| Opening | 2.3 ms (16.9 ms the first time) | 3.3 to 4.0 ms |

GPU time and the Quest's frame time were not measured.

## Still to do in the headset
- Reading distance and comfort, seated and standing; both eyes for real.
- Picking with the real rays, and with a real hat grab.
- Walking sideways past the hat signs.
- Quest frame time with a board open.
- Fight On, boxing, bow range and snooker boards in their real places (Editor renders only so far).
