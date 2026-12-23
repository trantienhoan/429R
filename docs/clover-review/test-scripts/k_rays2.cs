var tdr = panel.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();
if (tdr == null) return "no TrackedDeviceGraphicRaycaster on the panel: " + string.Join(",", System.Array.ConvertAll(panel.GetComponents<UnityEngine.Component>(), c => c.GetType().Name));
var page = Page(); var ptr = new UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceEventData(UnityEngine.EventSystems.EventSystem.current);
ptr.layerMask = ~0; var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
var which = UnityEditor.SessionState.GetString("CLOVER_RAYS", "home");
var pts = which == "knight" ? new[] { "head:-160,140", "body:-160,40", "beside(out):-275,150", "plinth:-160,-130", "nameplate:-150,-172" } : which == "home"
  ? new[] { "Resume:155,30", "Settings:155,-45", "Exit:155,-121", "MyKnight:-150,-172", "Knight:-160,40", "Title:155,108", "Emblem:0,200",
            "rimL:-375,60", "rimR:375,60", "tip:0,-262", "oldEdgeL:-190,0", "oldEdgeR:190,0", "cornerTR(out):385,265", "cornerBR(out):370,-240", "cornerBL(out):-370,-240", "beside(out):420,0" }
  : new[] { "row0:-170,90", "row1-:-301,28", "row1+:-39,28", "row2:-170,-34", "row3:-170,-96", "row4:170,90", "row5:170,28", "row6:170,-34", "row7-:39,-96", "row7+:301,-96", "Back:-100,-165", "Help:100,-165" };
foreach (var spec in pts) {
  var bits = spec.Split(':'); var xy = bits[1].Split(',');
  var local = new UnityEngine.Vector3(float.Parse(xy[0]), float.Parse(xy[1]), 0f);
  var world = page.TransformPoint(local);
  var fwd = panel.transform.forward;
  ptr.rayPoints = new System.Collections.Generic.List<UnityEngine.Vector3> { world - fwd * 0.3f, world + fwd * 0.05f };
  hits.Clear(); tdr.Raycast(ptr, hits);
  string top = "nothing";
  if (hits.Count > 0) { var g = hits[0].gameObject.transform; top = g.parent != null ? g.parent.name + "/" + g.name : g.name; }
  var btn = hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() : null;
  sb.Append(bits[0] + " -> " + top + (btn != null ? " [btn " + btn.name + "]" : "") + "; ");
}
return sb.ToString();
