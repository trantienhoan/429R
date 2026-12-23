var words = Page().Find("Home/Title/Words"); var hold = words.GetComponent<Game.Menus.PressAndHold>();
dom.SetData("clover_hold_was", hold.HoldSeconds); hold.HoldSeconds = 0.4f;
var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 77 };
dom.SetData("clover_ev", ev);
UnityEngine.EventSystems.ExecuteEvents.Execute(words.gameObject, ev, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
return "holding the title (0.4 s for the test, " + dom.GetData("clover_hold_was") + " s in the scene)";
