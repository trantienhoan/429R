var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var SF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var pm = UnityEngine.Object.FindAnyObjectByType<Game.Menus.PauseMenu>(UnityEngine.FindObjectsInactive.Include);
var cp = UnityEngine.Object.FindAnyObjectByType<Clover429.CloverPause>(UnityEngine.FindObjectsInactive.Include);
var CT = typeof(Clover429.CloverPause);
var PT = typeof(Game.Menus.PauseMenu);
System.Func<string, object> G = n => CT.GetField(n, F).GetValue(cp);
System.Action<string, object> S = (n, v) => CT.GetField(n, F).SetValue(cp, v);
System.Func<string, object> PG = n => PT.GetField(n, F).GetValue(pm);
System.Func<UnityEngine.RectTransform> Page = () => cp != null ? (UnityEngine.RectTransform)G("page") : null;
System.Action<UnityEngine.GameObject> Click = g => UnityEngine.EventSystems.ExecuteEvents.Execute(g, new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
System.Func<string, UnityEngine.GameObject> Key = p => Page().Find(p).gameObject;
var hud = UnityEngine.Object.FindAnyObjectByType<Game.Combat.PlayerHealthHUD>(UnityEngine.FindObjectsInactive.Include);
System.Func<string> Hud = () => {
  if (hud == null) return "hud=none";
  int on = 0, all = 0; foreach (var r in hud.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true)) { all++; if (r.enabled) on++; }
  return "hudAlpha=" + hud.GetComponent<UnityEngine.CanvasGroup>().alpha.ToString("F2") + " hudParticles=" + on + "/" + all + " hudActive=" + hud.gameObject.activeInHierarchy;
};
var dom = System.AppDomain.CurrentDomain;
if (dom.GetData("clover_sub") == null) { dom.SetData("clover_sub", "yes"); Game.Menus.PauseMenu.PauseChanged += () => dom.SetData("clover_pc", (int)(dom.GetData("clover_pc") ?? 0) + 1); }
System.Func<string> State = () => "paused=" + Game.Menus.PauseMenu.IsPaused + " held=" + Game.Menus.PauseMenu.IsHeld + " ts=" + UnityEngine.Time.timeScale + " audioPause=" + UnityEngine.AudioListener.pause + " pauseEvents=" + (dom.GetData("clover_pc") ?? 0);
var panel = (UnityEngine.GameObject)PG("panel");
System.Func<string> Parts = () => {
  var s = new System.Text.StringBuilder();
  foreach (UnityEngine.Transform t in panel.transform) s.Append(t.name + (t.gameObject.activeSelf ? ":on " : ":off "));
  var pg = Page(); if (pg != null) foreach (UnityEngine.Transform t in pg) if (t.name == "Home" || t.name == "Settings" || t.name == "Help") s.Append("[" + t.name + (t.gameObject.activeSelf ? ":on] " : ":off] "));
  return s.ToString();
};
var sb = new System.Text.StringBuilder();
if (Game.Saving.SaveManager.Profile != "_claude_test") return "WRONG PROFILE " + Game.Saving.SaveManager.Profile;
if (Game.Menus.PauseMenu.IsPaused) pm.Resume(); pm.Pause();
if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
Click(Key("Home/Rest & Exit"));
var lv = (UnityEngine.RectTransform)G("leave");
sb.Append("leaveOn=" + (lv != null && lv.gameObject.activeSelf) + " originalQuitOpen=" + ((UnityEngine.GameObject)PG("quitPanel")).activeSelf + " homeOn=" + ((UnityEngine.RectTransform)G("home")).gameObject.activeSelf + " " + State());
sb.Append(" | restKey=" + ((UnityEngine.UI.Button)G("restKey")).gameObject.activeSelf + " redream='" + ((TMPro.TMP_Text)G("redreamLabel")).text + "' | text=[" + ((TMPro.TMP_Text)G("leaveText")).text.Replace("\n", " / ") + "]");
foreach (var t in lv.GetComponentsInChildren<TMPro.TMP_Text>(true)) { t.ForceMeshUpdate(); if (t.isTextOverflowing) sb.Append(" OVERFLOW " + t.name); }
return sb.ToString();
