// Read only: the furniture's meshes as Unity has them, and what every prefab part wears. (execute_code body; writes one JSON next to the work files.)
var work = "C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-26/furniture/";
var list = System.IO.File.ReadAllLines(work + "dump_list.txt");
var sb = new System.Text.StringBuilder("{\"meshes\":[");
var inv = System.Globalization.CultureInfo.InvariantCulture;
System.Func<UnityEngine.Object, string> id = o => { string g; long f; return o != null && UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out g, out f) ? g + ":" + f : ""; };
System.Action<System.Collections.Generic.IEnumerable<float>> nums = a => { bool c = false; foreach (var x in a) { if (c) sb.Append(','); c = true; sb.Append(x.ToString("R", inv)); } };
bool first = true; int count = 0;
foreach (var path in list) {
  if (!path.EndsWith(".fbx")) continue;
  var model = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (model == null) { sb.Append(""); continue; }
  foreach (var r in model.GetComponentsInChildren<UnityEngine.Renderer>(true)) {
    var skin = r as UnityEngine.SkinnedMeshRenderer; var mf = r.GetComponent<UnityEngine.MeshFilter>(); var m = skin != null ? skin.sharedMesh : mf != null ? mf.sharedMesh : null;
    if (m == null) continue;
    var mx = model.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
    using (var all = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(m)) {
      var d = all[0]; int n = m.vertexCount;
      var v = new Unity.Collections.NativeArray<UnityEngine.Vector3>(n, Unity.Collections.Allocator.Temp); d.GetVertices(v);
      var nn = new Unity.Collections.NativeArray<UnityEngine.Vector3>(n, Unity.Collections.Allocator.Temp); if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) d.GetNormals(nn);
      var uv = new Unity.Collections.NativeArray<UnityEngine.Vector2>(n, Unity.Collections.Allocator.Temp); if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) d.GetUVs(0, uv);
      if (!first) sb.Append(",\n"); first = false; count++;
      sb.Append("{\"fbx\":\"" + path + "\",\"node\":\"" + r.name + "\",\"name\":\"" + m.name + "\",\"id\":\"" + id(m) + "\",\"readable\":" + (m.isReadable ? 1 : 0) + ",\"skinned\":" + (skin != null ? 1 : 0) + ",\"shapes\":" + m.blendShapeCount + ",\"color\":" + (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) ? 1 : 0) + ",\"uv2\":" + (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1) ? 1 : 0) + ",\"binds\":" + m.bindposeCount);
      sb.Append(",\"v\":["); nums(System.Linq.Enumerable.SelectMany(v, x => { var q = mx.MultiplyPoint3x4(x); return new[] { q.x, q.y, q.z }; }));
      sb.Append("],\"n\":["); nums(System.Linq.Enumerable.SelectMany(nn, x => { var q = mx.MultiplyVector(x).normalized; return new[] { q.x, q.y, q.z }; }));
      sb.Append("],\"uv\":["); nums(System.Linq.Enumerable.SelectMany(uv, x => new[] { x.x, x.y }));
      sb.Append("],\"subs\":["); for (int s = 0; s < m.subMeshCount; s++) { var info = d.GetSubMesh(s); var idx = new Unity.Collections.NativeArray<int>(info.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(idx, s); if (s > 0) sb.Append(','); sb.Append("{\"topo\":\"" + info.topology + "\",\"i\":[" + string.Join(",", idx) + "]}"); }
      sb.Append("]}");
    }
  }
}
sb.Append("],\n\"wears\":["); first = true;
var ids = new System.Collections.Generic.HashSet<string>(System.Linq.Enumerable.Where(list, x => x.EndsWith(".fbx")));
foreach (var path in list) {
  if (!path.EndsWith(".prefab")) continue;
  var root = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path); if (root == null) continue;
  var seen = new System.Collections.Generic.Dictionary<string, int>();
  foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) {
    var skin = r as UnityEngine.SkinnedMeshRenderer; var mf = r.GetComponent<UnityEngine.MeshFilter>(); var m = skin != null ? skin.sharedMesh : mf != null ? mf.sharedMesh : null;
    if (m == null) continue; var from = UnityEditor.AssetDatabase.GetAssetPath(m); if (!ids.Contains(from)) continue;
    var key = "\"mesh\":\"" + id(m) + "\",\"from\":\"" + System.IO.Path.GetFileName(from) + "/" + m.name + "\",\"on\":" + (r.enabled && r.gameObject.activeInHierarchy ? 1 : 0) + ",\"mats\":[" + string.Join(",", System.Linq.Enumerable.Select(r.sharedMaterials, x => "\"" + (x != null ? UnityEditor.AssetDatabase.GetAssetPath(x) + (x.name + ".mat" != System.IO.Path.GetFileName(UnityEditor.AssetDatabase.GetAssetPath(x)) ? "#" + x.name : "") : "") + "\"")) + "]";
    int k; seen.TryGetValue(key, out k); seen[key] = k + 1;
  }
  foreach (var p in seen) { if (!first) sb.Append(",\n"); first = false; sb.Append("{\"prefab\":\"" + path + "\",\"times\":" + p.Value + "," + p.Key + "}"); }
}
sb.Append("]}");
System.IO.File.WriteAllText(work + "unity.json", sb.ToString());
return count + " meshes, " + sb.Length / 1000 + " kB";
