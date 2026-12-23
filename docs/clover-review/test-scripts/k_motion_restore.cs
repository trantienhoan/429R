if (Clover429.CloverKey.ReducedMotion) Click(Key("Settings/Motion"));
var had2 = (bool)(System.AppDomain.CurrentDomain.GetData("k_hadpref") ?? false);
if (!had2) UnityEngine.PlayerPrefs.DeleteKey("429 Game.Clover.ReducedMotion");
UnityEngine.PlayerPrefs.Save();
Click(Key("Settings/Back"));
return "reduced=" + Clover429.CloverKey.ReducedMotion + " prefNow=" + UnityEngine.PlayerPrefs.HasKey("429 Game.Clover.ReducedMotion") + " homeOn=" + ((UnityEngine.RectTransform)G("home")).gameObject.activeSelf;
