var words = Page().Find("Home/Title/Words"); var hold = words.GetComponent<Game.Menus.PressAndHold>();
var ev = (UnityEngine.EventSystems.PointerEventData)dom.GetData("clover_ev");
UnityEngine.EventSystems.ExecuteEvents.Execute(words.gameObject, ev, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
hold.HoldSeconds = (float)dom.GetData("clover_hold_was");
var rp = (UnityEngine.GameObject)PG("resetConfirmPanel");
return "reset box open=" + rp.activeSelf + " heading='" + rp.transform.Find("Heading").GetComponent<TMPro.TMP_Text>().text + "' | " + Parts() + " hold back to " + hold.HoldSeconds;
