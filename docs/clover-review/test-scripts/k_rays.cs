// XR-style raycast through the event system at the knight's head, the plinth, and a key's face edge
if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
var es = UnityEngine.EventSystems.EventSystem.current;
var cam = UnityEngine.Camera.main;
var pg = Page();
System.Func<UnityEngine.Vector2, string> At = local => {
  var world = pg.TransformPoint(new UnityEngine.Vector3(local.x, local.y, 0f));
  var pe = new UnityEngine.EventSystems.PointerEventData(es) { position = cam.WorldToScreenPoint(world) };
  var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); es.RaycastAll(pe, hits);
  return hits.Count > 0 ? hits[0].gameObject.name + "<" + hits[0].gameObject.transform.parent.name : "nothing";
};
sb.Append("head(-160,140)=" + At(new UnityEngine.Vector2(-160f, 140f)));
sb.Append(" | body(-160,40)=" + At(new UnityEngine.Vector2(-160f, 40f)));
sb.Append(" | besideKnight(-275,120)=" + At(new UnityEngine.Vector2(-275f, 120f)));
sb.Append(" | resume=" + At(new UnityEngine.Vector2(155f, 30f)));
sb.Append(" | nameplate=" + At(new UnityEngine.Vector2(-150f, -172f)));
return sb.ToString();
