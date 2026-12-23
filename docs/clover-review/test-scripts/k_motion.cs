if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
var mk = (Clover429.CloverKnight)G("miniature");
var KT = typeof(Clover429.CloverKnight);
var head = (UnityEngine.Transform)KT.GetField("headBone", F).GetValue(mk);
var root = (UnityEngine.Transform)KT.GetField("root", F).GetValue(mk);
var resumeKey = Key("Home/Resume");
var look = resumeKey.transform.Find("Look");
var hit = resumeKey.transform.Find("Hit");
var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
float y0 = ((UnityEngine.RectTransform)look).anchoredPosition.y; var hitPos = ((UnityEngine.RectTransform)hit).position;
float yaw0 = root.localEulerAngles.y;
var drag = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current); drag.delta = new UnityEngine.Vector2(-40f, 0f);
mk.OnPointerDown(drag); mk.OnDrag(drag);
float yaw1 = (float)KT.GetField("yaw", F).GetValue(mk);
var dom2 = System.AppDomain.CurrentDomain; dom2.SetData("k_log", "");
float t0 = UnityEngine.Time.realtimeSinceStartup; int step = 0; var headRest = head.localRotation;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () => {
  float t = UnityEngine.Time.realtimeSinceStartup - t0;
  var la = ((UnityEngine.RectTransform)look).anchoredPosition.y;
  string s = (string)dom2.GetData("k_log");
  if (step == 0) { UnityEngine.EventSystems.ExecuteEvents.Execute(resumeKey, ev, UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler); mk.Nod(); step = 1; }
  if (step == 1 && t > 0.35f) { s += " hoverLift=" + la.ToString("F2") + " hitMoved=" + (((UnityEngine.RectTransform)hit).position - hitPos).magnitude.ToString("F5"); UnityEngine.EventSystems.ExecuteEvents.Execute(resumeKey, ev, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler); step = 2; }
  if (step >= 1 && step < 4) { float a = UnityEngine.Quaternion.Angle(headRest, head.localRotation); var mx = (float)(dom2.GetData("k_nod") ?? 0f); if (t < 0.7f && a > mx) dom2.SetData("k_nod", a); }
  if (step == 2 && t > 0.6f) { s += " pressSink=" + la.ToString("F2") + " scale=" + look.localScale.x.ToString("F3"); UnityEngine.EventSystems.ExecuteEvents.Execute(resumeKey, ev, UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler); step = 3; mk.Flourish(); }
  if (step == 3 && t > 1.1f) { var ap = (UnityEngine.Animations.AnimationMixerPlayable)KT.GetField("mixer", F).GetValue(mk); s += " exitRest=" + la.ToString("F2") + " flourishWeight=" + UnityEngine.Playables.PlayableExtensions.GetInputWeight(ap, 1).ToString("F2"); step = 4; }
  if (step == 4 && t > 1.6f) { s += " paused=" + Game.Menus.PauseMenu.IsPaused + " ts=" + UnityEngine.Time.timeScale; step = 5; UnityEditor.EditorApplication.update -= cb; s += " DONE"; }
  dom2.SetData("k_log", s);
};
UnityEditor.EditorApplication.update += cb;
return "started y0=" + y0.ToString("F2") + " yaw " + yaw0.ToString("F1") + " -> drag target " + yaw1.ToString("F1") + " reducedMotion=" + Clover429.CloverKey.ReducedMotion;
