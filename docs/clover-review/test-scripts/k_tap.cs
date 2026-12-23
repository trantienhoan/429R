var mk = (Clover429.CloverKnight)G("miniature");
var KT = typeof(Clover429.CloverKnight);
var head = (UnityEngine.Transform)KT.GetField("headBone", F).GetValue(mk);
var hand = (UnityEngine.Transform)KT.GetField("swordHand", F).GetValue(mk);
var root = (UnityEngine.Transform)KT.GetField("root", F).GetValue(mk);
var on = KT.GetMethod("OnShield", F);
System.Func<UnityEngine.Vector3, string> Tap = w => {
  var p = (UnityEngine.Vector2)on.Invoke(mk, new object[] { w });
  var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
  ev.pointerCurrentRaycast = new UnityEngine.EventSystems.RaycastResult { worldPosition = mk.transform.TransformPoint(new UnityEngine.Vector3(p.x, p.y, 0f)) };
  KT.GetField("nodAt", F).SetValue(mk, -10f); KT.GetField("actAt", F).SetValue(mk, -10f);
  mk.OnPointerDown(ev); mk.OnPointerClick(ev);
  return "at(" + p.x.ToString("F0") + "," + p.y.ToString("F0") + ") nod=" + ((float)KT.GetField("nodAt", F).GetValue(mk) > 0f) + " flourish=" + ((float)KT.GetField("actAt", F).GetValue(mk) > 0f);
};
sb.Append("helmet " + Tap(head.position + root.TransformVector(UnityEngine.Vector3.up * 0.25f)));
sb.Append(" | swordHand " + Tap(hand.position));
sb.Append(" | " + State());
return sb.ToString();
