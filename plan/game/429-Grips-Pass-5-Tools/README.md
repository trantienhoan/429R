# Test tools of Pass 4 and 5

Saved as `.txt` so that nothing runs them by accident. To use one, copy it out of the project and take off `.txt`. The paths inside (`C:/Users/Admin/...`, the scratchpad) belong to the K: PC: change them first.

- `mcpx.py`, `x.sh`: send a C# file to the open Unity Editor (MCP for Unity, port 8080). In the evening 8080 was down, and the same was done with Unity's own command line link on port 7801. `play.sh start.cs` starts Play on the test profile `_claude_test`.
- `fz.cs`, `fset.sh`: drop or break counted pumpkins and count what comes out, with a hard stop. `bat.cs`, `bat2.cs`: how far the drawn glove is from the fist along the bat. **Fix first in `fz.cs`:** its clean-up does not remove the `pumpkin_bag_drop` piles that are still opening, so the chain can go on after the stop.
- `memn.cs`: memory and object counts.
- `lr.cs`: take loose things from a distance. `chtake.cs`: one hand takes a thing from the other (metal chair). `handpic.cs`, `swap4.cs`, `strike4.cs`, `hset.cs`: handovers. `thr2.cs`: throws.
- `result-after-fix-*.txt`: the counts after the fix (`b5` = 5 bags, `b10` = 10, `z20` = 20 small ones, `b5-25s` = 5 bags with memory for 25 s). `result-bat-glove-switch-on.txt`: the bat with the switch on.
- `result-*.txt`: the pumpkin counts before it. `result-1-bag-60m.txt` doesn't count, see the [progress note](../429-Grips-Pass-5-progress.md).

Rules: only the profile `_claude_test`, delete its folder afterwards. Wait for DONE before starting the next script. After entering Play, do one throwaway grab first.
