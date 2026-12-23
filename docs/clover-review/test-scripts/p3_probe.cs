var mk = (Clover429.CloverKnight)G("miniature");
var at = mk.transform.position; var to = (UnityEngine.Camera.main.transform.position - at).normalized;
UnityEngine.LightProbes.GetInterpolatedProbe(at, null, out var p); var c = new UnityEngine.Color[1]; p.Evaluate(new[] { to }, c);
var lp = UnityEngine.LightmapSettings.lightProbes;
int lamps = 0; float lampLit = 0f;
foreach (var l in UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None)) { if (!l.isActiveAndEnabled) continue; lamps++; sb.Append(l.name + ":" + l.type + " i" + l.intensity.ToString("F2") + " baked=" + l.bakingOutput.isBaked + "/" + l.bakingOutput.lightmapBakeType + " d=" + UnityEngine.Vector3.Distance(l.transform.position, at).ToString("F1") + " r=" + l.range.ToString("F1") + "; "); }
return "probe=" + c[0] + " grey=" + c[0].grayscale.ToString("F3") + " probes=" + (lp != null ? lp.count : 0) + " ambientMode=" + UnityEngine.RenderSettings.ambientMode + " lamps=" + lamps + " | " + sb;
