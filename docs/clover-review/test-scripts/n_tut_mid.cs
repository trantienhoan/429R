typeof(Game.Menus.TutorialNotice).GetField("shownAt", F).SetValue(tn, UnityEngine.Time.unscaledTime - 0.8f);
typeof(Game.Menus.TutorialNotice).GetMethod("Update", F).Invoke(tn, null);
Tick();
