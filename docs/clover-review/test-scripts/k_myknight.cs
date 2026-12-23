if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
Click(Key("Home/My Knight"));
var mkPage = (UnityEngine.RectTransform)G("myKnight");
sb.Append("myKnightOn=" + mkPage.gameObject.activeSelf + " homeOn=" + ((UnityEngine.RectTransform)G("home")).gameObject.activeSelf + " stageOn=" + ((UnityEngine.RectTransform)G("stage")).gameObject.activeSelf + " " + State());
sb.Append(" | gear=[" + ((TMPro.TMP_Text)G("gearText")).text.Replace("\n", " / ") + "] powers=[" + ((TMPro.TMP_Text)G("powersText")).text.Replace("\n", " / ") + "]");
foreach (var t in mkPage.GetComponentsInChildren<TMPro.TMP_Text>(true)) { t.ForceMeshUpdate(); sb.Append(" | " + t.name + " font=" + t.font.name + " size=" + t.fontSize.ToString("F1") + (t.isTextOverflowing ? " OVERFLOW" : "")); }
return sb.ToString();
