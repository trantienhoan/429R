if (Game.Menus.PauseMenu.IsPaused) pm.Resume(); pm.Pause();
if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
Click(Key("Home/Rest & Exit"));
var lv = (UnityEngine.RectTransform)G("leave");
sb.Append("leaveOn=" + (lv != null && lv.gameObject.activeSelf) + " originalQuitOpen=" + ((UnityEngine.GameObject)PG("quitPanel")).activeSelf + " homeOn=" + ((UnityEngine.RectTransform)G("home")).gameObject.activeSelf + " " + State());
sb.Append(" | restKey=" + ((UnityEngine.UI.Button)G("restKey")).gameObject.activeSelf + " redream='" + ((TMPro.TMP_Text)G("redreamLabel")).text + "' | text=[" + ((TMPro.TMP_Text)G("leaveText")).text.Replace("\n", " / ") + "]");
foreach (var t in lv.GetComponentsInChildren<TMPro.TMP_Text>(true)) { t.ForceMeshUpdate(); if (t.isTextOverflowing) sb.Append(" OVERFLOW " + t.name); }
return sb.ToString();
