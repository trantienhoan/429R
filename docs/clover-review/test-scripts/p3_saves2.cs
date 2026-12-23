if (Game.Menus.PauseMenu.IsPaused) pm.Resume(); pm.Pause();
if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
Click(Key("Home/Settings")); Click(Key("Settings/Save Slot"));
var sv = (UnityEngine.RectTransform)G("saves");
sb.Append("savesOn=" + sv.gameObject.activeSelf + " | slot=[" + ((TMPro.TMP_Text)G("saveText")).text.Replace("\n", " / ") + "] empty='" + ((TMPro.TMP_Text)G("emptyLabel")).text + "' emptyOn=" + ((UnityEngine.UI.Button)G("emptyKey")).interactable + " optionsOn=" + ((UnityEngine.UI.Button)G("optionsKey")).interactable + " note='" + ((TMPro.TMP_Text)G("optionsNote")).text.Replace("\n", " / ") + "' slotNow=" + Game.Saving.SaveManager.CurrentSlot);
foreach (var t in sv.GetComponentsInChildren<TMPro.TMP_Text>(true)) { t.ForceMeshUpdate(); if (t.isTextOverflowing) sb.Append(" OVERFLOW " + t.name); }
return sb.ToString();
