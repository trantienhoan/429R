using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// Pictures of prefabs as they look now (with their real materials), for showing a theme's pieces to the user.
    /// Each shot renders in a preview scene (the open scene isn't touched) and is written as one PNG; nothing in the
    /// project changes. Animators are off, so skinned parts hold their bind pose.
    /// </summary>
    public static class ThemePictures
    {
        public class Shot
        {
            public string prefab;
            public string part = "";           // only the renderers under this part ("" = the whole prefab)
            public string file;                // PNG name (without folder)
            public Vector3 view = new(0.45f, 0.3f, 1f); // from the target towards the camera (+Z = the prefab's front)
            public float zoom = 1.15f;         // > 1 = farther
            public bool showInactive;          // also show renderers that are off in the prefab
            public string[] hide = { };        // part names to hide (exact object names)
        }

        /// <summary>Renders each shot into Folder/<file>. Returns one line per shot.</summary>
        public static string Render(string folder, IEnumerable<Shot> shots, int size = 512)
        {
            Directory.CreateDirectory(folder);
            var log = new System.Text.StringBuilder();
            foreach (var shot in shots)
                log.AppendLine(RenderOne(folder, shot, size));
            return log.ToString();
        }

        private static string RenderOne(string folder, Shot shot, int size)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(shot.prefab);
            if (prefab == null) return "no prefab " + shot.prefab;
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var focus = ThemeMenu.FindPart(go.transform, shot.part);
                if (focus == null) return "no part " + shot.part + " in " + shot.prefab;
                foreach (var a in go.GetComponentsInChildren<Animator>(true)) a.enabled = false;
                var hide = new HashSet<string>(shot.hide);
                Bounds b = default;
                bool any = false;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    bool under = r.transform == focus || r.transform.IsChildOf(focus);
                    bool hidden = false;
                    for (var t = r.transform; t != null; t = t.parent) if (hide.Contains(t.name)) hidden = true;
                    if (!under || hidden || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer)
                    {
                        r.enabled = false;
                        continue;
                    }
                    if (shot.showInactive)
                        for (var t = r.transform; t != null; t = t.parent) t.gameObject.SetActive(true);
                    if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
                    if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
                    if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
                }
                if (!any) return "nothing to show in " + shot.prefab + " " + shot.part;

                var dir = go.transform.TransformDirection(shot.view.normalized);
                void Light(string name, Vector3 from, float intensity, Color c)
                {
                    var lg = new GameObject(name);
                    SceneManager.MoveGameObjectToScene(lg, scene);
                    var l = lg.AddComponent<Light>();
                    l.type = LightType.Directional;
                    l.intensity = intensity;
                    l.color = c;
                    l.shadows = LightShadows.Soft;
                    lg.transform.rotation = Quaternion.LookRotation(-from.normalized);
                }
                // Lit from the camera's side: key up and to the right, cool fill from the left, a rim from behind.
                var flat = new Vector3(dir.x, 0, dir.z).sqrMagnitude > 1e-4f ? new Vector3(dir.x, 0, dir.z).normalized : Vector3.forward;
                Light("Key", Quaternion.AngleAxis(-40, Vector3.up) * flat + Vector3.up * 0.9f, 1.2f, new Color(1f, 0.96f, 0.9f));
                Light("Fill", Quaternion.AngleAxis(70, Vector3.up) * flat + Vector3.up * 0.2f, 0.45f, new Color(0.75f, 0.85f, 1f));
                Light("Rim", -flat + Vector3.up * 0.6f, 0.5f, Color.white);

                var camGo = new GameObject("Cam");
                SceneManager.MoveGameObjectToScene(camGo, scene);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = scene;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.10f, 0.12f, 0.18f);
                cam.fieldOfView = 30;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 200f;
                float dist = b.extents.magnitude / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * shot.zoom;
                camGo.transform.position = b.center + dir * dist;
                camGo.transform.LookAt(b.center, Mathf.Abs(dir.y) > 0.95f ? Vector3.forward : Vector3.up);

                var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                string path = Path.Combine(folder, shot.file);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                return "wrote " + path;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
