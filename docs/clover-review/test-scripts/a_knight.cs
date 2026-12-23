var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/Player/Knight.prefab");
var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab);
go.transform.position = new UnityEngine.Vector3(0f, -500f, 0f); go.transform.rotation = UnityEngine.Quaternion.identity;
var b = new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero); bool has = false;
foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(false)) { if (r is UnityEngine.ParticleSystemRenderer) continue; if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
var camGo = new UnityEngine.GameObject("KnightCam"); var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.1f, 0.1f, 0.12f, 1f); cam.fieldOfView = 30f;
var lightGo = new UnityEngine.GameObject("KnightLight"); var l = lightGo.AddComponent<UnityEngine.Light>(); l.type = UnityEngine.LightType.Directional; l.intensity = 1.2f; lightGo.transform.rotation = UnityEngine.Quaternion.Euler(30f, 160f, 0f);
var sb = new System.Text.StringBuilder("bounds=" + b.size.ToString("F2"));
foreach (var side in new[] { 1f, -1f }) {
  // the prefab's own front is +Z or -Z: render both, the report names them
  float d = b.extents.magnitude / UnityEngine.Mathf.Tan(15f * UnityEngine.Mathf.Deg2Rad) * 1.05f;
  cam.transform.position = b.center + new UnityEngine.Vector3(0f, 0f, side * d); cam.transform.LookAt(b.center);
  var rt = new UnityEngine.RenderTexture(800, 800, 24); rt.antiAliasing = 4; cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(800, 800, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 800, 800), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
  var file = @"K:\Repository\429R\docs\clover-review\screenshots\00_knight_prefab_" + (side > 0 ? "plusZ" : "minusZ") + ".png";
  System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)); System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
  UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); sb.Append(" | " + System.IO.Path.GetFileName(file));
}
var names = new System.Text.StringBuilder(); foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) { names.Append(r.name + (r.gameObject.activeInHierarchy ? "" : "(off)") + ","); if (names.Length > 600) break; }
UnityEngine.Object.DestroyImmediate(camGo); UnityEngine.Object.DestroyImmediate(lightGo); UnityEngine.Object.DestroyImmediate(go);
return sb + " | renderers: " + names;
