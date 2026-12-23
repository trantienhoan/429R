var h = Key("Confirm/Hold").GetComponent<Clover429.CloverHold>();
Click(Key("Confirm/Hold"));
h.OnPointerDown(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 77 });
UnityEngine.PlayerPrefs.SetInt("Clover Test Marker", 1);
return "hold down (a click alone did nothing: confirmOn=" + ((UnityEngine.RectTransform)G("confirm")).gameObject.activeSelf + ") marker set t=" + UnityEngine.Time.realtimeSinceStartup.ToString("F1");
