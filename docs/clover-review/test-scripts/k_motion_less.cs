var had = UnityEngine.PlayerPrefs.HasKey("429 Game.Clover.ReducedMotion");
System.AppDomain.CurrentDomain.SetData("k_hadpref", had);
Click(Key("Home/Settings"));
Click(Key("Settings/Motion"));
var lbl = ((TMPro.TMP_Text)G("motionLabel")).text;
return "reduced=" + Clover429.CloverKey.ReducedMotion + " label=" + lbl + " prefHadBefore=" + had;
