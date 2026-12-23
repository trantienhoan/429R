pm.Pause();
var mk = (Clover429.CloverKnight)G("miniature");
var held = (System.Collections.IDictionary)typeof(Clover429.CloverKnight).GetField("held", F).GetValue(mk);
var pg = Page();
foreach (System.Collections.DictionaryEntry e in held) { var go = (UnityEngine.GameObject)e.Value; if (go == null) { sb.Append("null copy | "); continue; }
  var b = new UnityEngine.Bounds(); bool has = false; int n = 0; foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) { n++; if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
  var lo = pg.InverseTransformPoint(b.min); var hi = pg.InverseTransformPoint(b.max);
  sb.Append(go.name + "@" + go.transform.parent.name + (go.activeInHierarchy ? ":on" : ":off") + " meshes=" + n + " x" + lo.x.ToString("F0") + ".." + hi.x.ToString("F0") + " y" + lo.y.ToString("F0") + ".." + hi.y.ToString("F0") + " | "); }
return sb.ToString();
