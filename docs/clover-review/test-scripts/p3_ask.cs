var which = UnityEditor.SessionState.GetString("CLOVER_ASK", "Empty Slot");
Click(Key("Save Slot/" + which));
var cf = (UnityEngine.RectTransform)G("confirm");
sb.Append("confirmOn=" + cf.gameObject.activeSelf + " title='" + ((TMPro.TMP_Text)G("confirmTitle")).text + "' hold='" + ((TMPro.TMP_Text)G("confirmHoldLabel")).text + "' | text=[" + ((TMPro.TMP_Text)G("confirmText")).text.Replace("\n", " / ") + "]");
foreach (var t in cf.GetComponentsInChildren<TMPro.TMP_Text>(true)) { t.ForceMeshUpdate(); if (t.isTextOverflowing) sb.Append(" OVERFLOW " + t.name); }
return sb.ToString();
