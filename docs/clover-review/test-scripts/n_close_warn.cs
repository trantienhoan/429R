typeof(Game.Menus.HealthWarning).GetField("shownAt", F).SetValue(hw, -100f);
typeof(Game.Menus.HealthWarning).GetField("closing", F).SetValue(hw, true);
return "closing; warn=" + Game.Menus.HealthWarning.IsShowing + " cut=" + Game.Menus.OpeningCutscene.IsPlaying;
