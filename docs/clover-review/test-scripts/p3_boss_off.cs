var cpProp = typeof(Game.Saving.Checkpoints).GetProperty("Current");
pm.Resume(); cpProp.SetValue(null, (string)dom.GetData("clover_cp") ?? ""); pm.Pause();
return "checkpoint back to '" + Game.Saving.Checkpoints.Current + "' atBoss=" + Game.Saving.Checkpoints.AtBoss;
