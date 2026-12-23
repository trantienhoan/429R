var pm2 = UnityEngine.Object.FindAnyObjectByType<Game.Menus.PauseMenu>(UnityEngine.FindObjectsInactive.Include);
var cp2 = UnityEngine.Object.FindAnyObjectByType<Clover429.CloverPause>(UnityEngine.FindObjectsInactive.Include);
return "after reload: cp='" + Game.Saving.Checkpoints.Current + "' resumed=" + Game.Saving.Checkpoints.HasResumed + " stage=" + Game.GameStages.ActiveState() + " clover in scene=" + (cp2 != null) + " ts=" + UnityEngine.Time.timeScale + " paused=" + Game.Menus.PauseMenu.IsPaused + " profile=" + Game.Saving.SaveManager.Profile;
