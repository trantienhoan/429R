Click(Key("Confirm/Cancel"));
return "cancel -> savesOn=" + ((UnityEngine.RectTransform)G("saves")).gameObject.activeSelf + " confirmOn=" + ((UnityEngine.RectTransform)G("confirm")).gameObject.activeSelf + " slot=" + Game.Saving.SaveManager.CurrentSlot;
