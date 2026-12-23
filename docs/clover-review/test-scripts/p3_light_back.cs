var lights = (System.Collections.Generic.List<UnityEngine.Light>)dom.GetData("clover_lights"); int n = 0;
if (lights != null) foreach (var l in lights) if (l != null) { l.enabled = true; n++; }
var a = (object[])dom.GetData("clover_amb");
if (a != null) { UnityEngine.RenderSettings.ambientMode = (UnityEngine.Rendering.AmbientMode)a[0]; UnityEngine.RenderSettings.ambientLight = (UnityEngine.Color)a[1]; UnityEngine.RenderSettings.ambientProbe = (UnityEngine.Rendering.SphericalHarmonicsL2)a[2]; UnityEngine.RenderSettings.ambientIntensity = (float)a[3]; }
var mk = (Clover429.CloverKnight)G("miniature");
if (dom.GetData("clover_bright") != null) typeof(Clover429.CloverKnight).GetField("brightAtLeast", F).SetValue(mk, dom.GetData("clover_bright"));
dom.SetData("clover_lights", null); dom.SetData("clover_amb", null);
if (Game.Menus.PauseMenu.IsPaused) pm.Resume(); pm.Pause();
return "lights back " + n + " glow=" + mk.Glowing.ToString("F2");
