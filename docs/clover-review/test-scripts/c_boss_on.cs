var cpProp = typeof(Game.Saving.Checkpoints).GetProperty("Current");
dom.SetData("clover_cp", Game.Saving.Checkpoints.Current);
pm.Resume(); cpProp.SetValue(null, "CP Boss"); pm.Pause();
return "atBoss=" + Game.Saving.Checkpoints.AtBoss + " label='" + ((TMPro.TMP_Text)G("exitLabel")).text + "' " + State();
