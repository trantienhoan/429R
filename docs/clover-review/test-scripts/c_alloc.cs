if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
var late = CT.GetMethod("LateUpdate", F); late.Invoke(cp, null);
long a0 = System.GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 1000; i++) late.Invoke(cp, null);
long a1 = System.GC.GetAllocatedBytesForCurrentThread();
long r0 = System.GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) CT.GetMethod("Refresh", F); long r1 = System.GC.GetAllocatedBytesForCurrentThread();
return "LateUpdate x1000 allocated " + (a1 - a0) + " bytes (reflection call overhead included; empty loop of GetMethod x1000 = " + (r1 - r0) + " bytes)";
