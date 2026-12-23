var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; int n = 0;
foreach (var hw in UnityEngine.Object.FindObjectsByType<Game.Menus.HealthWarning>(UnityEngine.FindObjectsSortMode.None)) { if (!hw.enabled) continue; typeof(Game.Menus.HealthWarning).GetField("shownAt", fl).SetValue(hw, -100f); typeof(Game.Menus.HealthWarning).GetField("closing", fl).SetValue(hw, true); n++; }
var menu = UnityEngine.Object.FindAnyObjectByType<Game.Menus.SaveSlotMenu>(UnityEngine.FindObjectsInactive.Include);
var st = menu == null ? "no menu" : typeof(Game.Menus.SaveSlotMenu).GetField("step", fl).GetValue(menu).ToString();
return "closing " + n + " warning=" + Game.Menus.HealthWarning.IsShowing + " menu=" + st + " cut=" + Game.Menus.OpeningCutscene.IsPlaying;
