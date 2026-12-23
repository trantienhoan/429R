var cpProp = typeof(Game.Saving.Checkpoints).GetProperty("Current");
var was = (string)dom.GetData("clover_cp"); pm.Resume(); cpProp.SetValue(null, was ?? ""); pm.Pause();
var msg = ((UnityEngine.GameObject)PG("quitPanel")).transform.Find("Message").GetComponent<TMPro.TMP_Text>().text;
return "checkpoint back to '" + Game.Saving.Checkpoints.Current + "' atBoss=" + Game.Saving.Checkpoints.AtBoss + " label='" + ((TMPro.TMP_Text)G("exitLabel")).text + "' quit msg now='" + msg.Replace("\n", " / ") + "'";
