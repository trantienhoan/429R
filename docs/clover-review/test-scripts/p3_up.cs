var h = Key("Confirm/Hold").GetComponent<Clover429.CloverHold>();
float p = h.Progress; bool fillOn = h.Fill != null && h.Fill.gameObject.activeSelf;
h.OnPointerUp(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 77 });
return "let go early at progress=" + p.ToString("F2") + " fillOn=" + fillOn + " -> still confirmOn=" + ((UnityEngine.RectTransform)G("confirm")).gameObject.activeSelf + " slot=" + Game.Saving.SaveManager.CurrentSlot + " t=" + UnityEngine.Time.realtimeSinceStartup.ToString("F1");
