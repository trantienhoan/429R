var menu = UnityEngine.Object.FindAnyObjectByType<Game.Menus.SaveSlotMenu>(UnityEngine.FindObjectsInactive.Include);
var st = typeof(Game.Menus.SaveSlotMenu).GetField("step", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(menu).ToString();
var tn = Game.Menus.TutorialNotice.Find();
return (st == "Done" && Game.Saving.Checkpoints.HasResumed ? "OK in game" : st) + " cp='" + Game.Saving.Checkpoints.Current + "' stage=" + Game.GameStages.ActiveState() + " ts=" + UnityEngine.Time.timeScale + " held=" + Game.Menus.PauseMenu.IsHeld + " notice=" + (tn != null && tn.IsShowing) + " profile=" + Game.Saving.SaveManager.Profile;
