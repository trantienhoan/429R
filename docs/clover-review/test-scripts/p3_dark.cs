// a dark room: every light off, no ambient; reopen so the figure measures again
var lights = new System.Collections.Generic.List<UnityEngine.Light>();
foreach (var l in UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None)) if (l.enabled) { l.enabled = false; lights.Add(l); }
dom.SetData("clover_lights", lights);
dom.SetData("clover_amb", new object[] { UnityEngine.RenderSettings.ambientMode, UnityEngine.RenderSettings.ambientLight, UnityEngine.RenderSettings.ambientProbe, UnityEngine.RenderSettings.ambientIntensity });
UnityEngine.RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; UnityEngine.RenderSettings.ambientLight = new UnityEngine.Color(0.02f, 0.02f, 0.03f);
var sh = new UnityEngine.Rendering.SphericalHarmonicsL2(); sh.AddAmbientLight(new UnityEngine.Color(0.02f, 0.02f, 0.03f)); UnityEngine.RenderSettings.ambientProbe = sh;
var mk = (Clover429.CloverKnight)G("miniature");
var bright = typeof(Clover429.CloverKnight).GetField("brightAtLeast", F);
if (dom.GetData("clover_bright") == null) dom.SetData("clover_bright", bright.GetValue(mk));
var want = UnityEditor.SessionState.GetString("CLOVER_BRIGHT", "");
if (want != "") bright.SetValue(mk, float.Parse(want, System.Globalization.CultureInfo.InvariantCulture));
if (Game.Menus.PauseMenu.IsPaused) pm.Resume(); pm.Pause();
return "lights off " + lights.Count + " glow=" + mk.Glowing.ToString("F2") + " bright=" + bright.GetValue(mk) + " " + State();
