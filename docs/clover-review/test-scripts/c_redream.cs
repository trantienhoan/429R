if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
Click(Key("Home/Rest & Exit"));
var qp = (UnityEngine.GameObject)PG("quitPanel"); var re = qp.transform.Find("Buttons/Re-Dream").gameObject;
dom.SetData("clover_redream_from", Game.Saving.Checkpoints.Current + " scene t=" + UnityEngine.Time.realtimeSinceStartup.ToString("F0"));
Click(re);
return "Re-Dream pressed from cp '" + dom.GetData("clover_redream_from") + "' -> paused=" + Game.Menus.PauseMenu.IsPaused + " ts=" + UnityEngine.Time.timeScale;
