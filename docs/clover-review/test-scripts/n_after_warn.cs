var menu = UnityEngine.Object.FindAnyObjectByType<Game.Menus.SaveSlotMenu>(UnityEngine.FindObjectsInactive.Include);
var st = typeof(Game.Menus.SaveSlotMenu).GetField("step", F).GetValue(menu).ToString();
return "warnShowing=" + Game.Menus.HealthWarning.IsShowing + " warnEnabled=" + hw.enabled + " panelOn=" + hw.transform.Find("Health Warning Panel").gameObject.activeSelf + " cut=" + Game.Menus.OpeningCutscene.IsPlaying + " menu=" + st + " pauseBlocked=" + Game.Menus.PauseMenu.IsOpeningBlocked;
