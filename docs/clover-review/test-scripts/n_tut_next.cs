typeof(Game.Menus.TutorialNotice).GetField("shownAt", F).SetValue(tn, UnityEngine.Time.unscaledTime - 5f);
tn.Next(); return "next; page=" + typeof(Game.Menus.TutorialNotice).GetField("page", F).GetValue(tn) + " moving=" + typeof(Game.Menus.TutorialNotice).GetField("moving", F).GetValue(tn);
