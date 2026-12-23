if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
var mk = (Clover429.CloverKnight)G("miniature");
sb.Append(State() + " built=" + G("built") + " broken=" + G("broken"));
if (mk == null) return sb.Append(" miniature=NONE").ToString();
var KT = typeof(Clover429.CloverKnight);
System.Func<string, object> KG = n => KT.GetField(n, F).GetValue(mk);
var root = (UnityEngine.Transform)KG("root");
sb.Append(" ready=" + mk.Ready + " active=" + mk.gameObject.activeInHierarchy + " parent=" + mk.transform.parent.name + " pictureOn=" + ((UnityEngine.UI.RawImage)G("knight")).gameObject.activeSelf);
if (root == null) return sb.ToString();
var pg = Page();
int rends = 0, on = 0; var b = new UnityEngine.Bounds(); bool has = false;
foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) { rends++; if (!r.enabled || !r.gameObject.activeInHierarchy) continue; on++; if (r is UnityEngine.SkinnedMeshRenderer || r is UnityEngine.MeshRenderer) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); } }
var lo = pg.InverseTransformPoint(b.min); var hi = pg.InverseTransformPoint(b.max);
sb.Append(" | renderers=" + rends + " shown=" + on + " pageBounds x" + lo.x.ToString("F0") + ".." + hi.x.ToString("F0") + " y" + lo.y.ToString("F0") + ".." + hi.y.ToString("F0") + " z" + lo.z.ToString("F0") + ".." + hi.z.ToString("F0") + " modelScale=" + ((float)KG("modelScale")).ToString("F1"));
var comps = new System.Collections.Generic.Dictionary<string, int>();
foreach (var c in root.GetComponentsInChildren<UnityEngine.Component>(true)) { var n = c.GetType().Name; comps[n] = comps.TryGetValue(n, out var k) ? k + 1 : 1; }
sb.Append(" | parts:"); foreach (var kv in comps) sb.Append(" " + kv.Key + "x" + kv.Value);
var g = (UnityEngine.Playables.PlayableGraph)KG("graph");
sb.Append(" | graph=" + g.IsValid() + (g.IsValid() ? " playing=" + g.IsPlaying() + " mode=" + g.GetTimeUpdateMode() : ""));
sb.Append(" | armor:"); foreach (var o in (System.Collections.IEnumerable)KG("worn")) { var p = ((System.ValueTuple<string, UnityEngine.GameObject>)o).Item2; sb.Append(" " + p.name + "@" + p.transform.parent.name + (p.activeSelf ? ":on" : ":off")); }
int badges = 0; foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "Clover Badge") badges++;
sb.Append(" | badges=" + badges + " layer=" + UnityEngine.LayerMask.LayerToName(root.gameObject.layer) + " stageLayer=" + UnityEngine.LayerMask.LayerToName(pg.gameObject.layer));
sb.Append(" | Parts " + Parts());
return sb.ToString();
