var menu = UnityEngine.Object.FindAnyObjectByType<Game.Menus.SaveSlotMenu>(UnityEngine.FindObjectsInactive.Include);
var st = typeof(Game.Menus.SaveSlotMenu).GetField("step", F).GetValue(menu).ToString();
var f = Game.Saving.SaveManager.SlotPath(3);
return "after: slot=" + Game.Saving.SaveManager.CurrentSlot + " step=" + st + " resumed=" + Game.Saving.Checkpoints.HasResumed + " cp='" + Game.Saving.Checkpoints.Current + "' slot3File=" + System.IO.File.Exists(f) + " marker=" + UnityEngine.PlayerPrefs.HasKey("Clover Test Marker") + " motionKey=" + UnityEngine.PlayerPrefs.HasKey("429 Game.Clover.ReducedMotion") + " armor=" + string.Join(",", Game.Combat.KnightArmor.Found) + " ts=" + UnityEngine.Time.timeScale + " profile=" + Game.Saving.SaveManager.Profile;
