if (Game.Menus.PauseMenu.IsPaused) pm.Resume(); pm.Pause(); Click(Key("Home/Rest & Exit"));
dom.SetData("clover_rd", Game.Saving.Checkpoints.Current + "|" + string.Join(",", Game.Combat.KnightArmor.Found));
Click(Key("Rest & Exit/Re-Dream"));
return "Re-Dream pressed from '" + dom.GetData("clover_rd") + "'";
