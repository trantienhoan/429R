typeof(Game.Menus.HealthWarning).GetField("shownAt", F).SetValue(hw, UnityEngine.Time.unscaledTime - 2.2f);
typeof(Game.Menus.HealthWarning).GetMethod("Update", F).Invoke(hw, null);
Tick();
