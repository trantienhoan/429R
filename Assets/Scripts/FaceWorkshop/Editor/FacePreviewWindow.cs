using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Bonus;
using UnityEditor;
using UnityEngine;

namespace Game.FaceWorkshop.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Face Workshop > Preview: any drawing on any of the snowball heads, without Play - the check face,
    /// one of the gallery's, or a PNG from the disk - with the squash and turn of a punch. Shows how much of the picture
    /// the head really uses. Changes nothing.
    /// </summary>
    public class FacePreviewWindow : EditorWindow
    {
        private PreviewRenderUtility stage;
        private FaceWorkshopSettings settings;
        private Material worn;
        private Texture2D picture;
        private string source = "the check face";
        private int shape;
        private float turn = 0f, tilt = 8f, squashX = 1f, squashY = 1f, spin;
        private bool guide = true;

        [MenuItem("Tools/429 Game/Face Workshop/Preview", false, 20)]
        private static void Open() => GetWindow<FacePreviewWindow>("Face Preview").minSize = new Vector2(420f, 520f);

        private void OnEnable()
        {
            settings = AssetDatabase.LoadAssetAtPath<FaceWorkshopSettings>(FaceWorkshopMenu.SettingsPath);
            stage = new PreviewRenderUtility();
            stage.camera.fieldOfView = 28f;
            stage.camera.nearClipPlane = 0.01f;
            stage.camera.farClipPlane = 20f;
            stage.camera.clearFlags = CameraClearFlags.SolidColor;
            stage.camera.backgroundColor = new Color(0.16f, 0.2f, 0.3f);
            Show(FaceTestPictures.Make(0), "the check face");
        }

        private void OnDisable()
        {
            stage?.Cleanup();
            if (picture != null) DestroyImmediate(picture);
            if (worn != null) DestroyImmediate(worn);
        }

        private void Show(Color32[] pixels, string from)
        {
            if (pixels == null || settings == null || settings.stockMaterial == null) return;
            if (picture == null) picture = new Texture2D(FaceCanvas.Size, FaceCanvas.Size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            picture.SetPixels32(pixels);
            picture.Apply(true, false);
            if (worn == null) worn = new Material(settings.stockMaterial) { hideFlags = HideFlags.HideAndDontSave };
            foreach (string slot in new[] { "_BaseMap", "_MainTex", "_EmissionMap" }) if (worn.HasProperty(slot)) worn.SetTexture(slot, picture);
            source = from;
            Repaint();
        }

        private void OnGUI()
        {
            if (settings == null || settings.shapes.Length == 0)
            {
                EditorGUILayout.HelpBox("Run Tools > 429 Game > Face Workshop > Set Up Or Refresh first.", MessageType.Info);
                return;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Check face")) Show(FaceTestPictures.Make(0), "the check face");
                if (GUILayout.Button("A saved face..."))
                {
                    var menu = new GenericMenu();
                    foreach (var (name, path) in Saved()) menu.AddItem(new GUIContent(name), false, () => Show(FaceFile.ReadFace(path), name));
                    if (menu.GetItemCount() == 0) menu.AddDisabledItem(new GUIContent("Nothing saved yet"));
                    menu.ShowAsContext();
                }
                if (GUILayout.Button("A 512 x 512 PNG..."))
                {
                    string path = EditorUtility.OpenFilePanel("A face", "", "png");
                    if (path.Length > 0)
                    {
                        var pixels = FaceFile.ReadFace(path);
                        if (pixels == null) ShowNotification(new GUIContent("Not a 512 x 512 PNG"));
                        Show(pixels, Path.GetFileName(path));
                    }
                }
            }
            shape = EditorGUILayout.Popup("Head", Mathf.Clamp(shape, 0, settings.shapes.Length - 1), settings.shapes.Select(s => s.name).ToArray());
            turn = EditorGUILayout.Slider("Seen from the side", turn, -75f, 75f);
            tilt = EditorGUILayout.Slider("Seen from above", tilt, -40f, 60f);
            squashX = EditorGUILayout.Slider("Squash across", squashX, 0.6f, 1.5f);
            squashY = EditorGUILayout.Slider("Squash down", squashY, 0.6f, 1.5f);
            spin = EditorGUILayout.Slider("Knocked out (turn)", spin, -40f, 40f);
            guide = EditorGUILayout.Toggle("The picture beside it", guide);
            EditorGUILayout.LabelField(source + " on " + settings.shapes[shape].name);
            var area = GUILayoutUtility.GetRect(10f, 10f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || worn == null) return;
            GUI.DrawTexture(area, Draw(area), ScaleMode.StretchToFill, false);
            if (guide && picture != null)
            {
                var small = new Rect(area.x + 8f, area.y + 8f, 110f, 110f);
                EditorGUI.DrawRect(small, new Color(0.8f, 0.87f, 0.95f));
                GUI.DrawTexture(small, picture);
            }
        }

        private Texture Draw(Rect area)
        {
            var s = settings.shapes[shape];
            var mesh = Instantiate(s.full);
            mesh.uv = s.full.uv.Select(p => Moved(p)).ToArray();
            var forward = Vector3.Cross(s.right, s.up).normalized;
            // (The patch's outside is where its normals look.)
            var normal = Vector3.zero;
            foreach (var n in s.full.normals) normal += n;
            if (Vector3.Dot(forward, normal) < 0f) forward = -forward;
            float size = s.full.bounds.extents.magnitude;
            var eye = Quaternion.AngleAxis(turn, s.up) * Quaternion.AngleAxis(tilt, s.right) * forward;
            stage.BeginPreview(area, GUIStyle.none);
            stage.camera.transform.position = s.full.bounds.center + eye * size * 4.6f;
            stage.camera.transform.rotation = Quaternion.LookRotation(-eye, s.up);
            stage.lights[0].intensity = 1.1f;
            stage.lights[0].transform.rotation = Quaternion.LookRotation(-eye - s.up * 0.4f, s.up);
            stage.DrawMesh(mesh, Matrix4x4.identity, worn, 0);
            stage.camera.Render();
            var seen = stage.EndPreview();
            DestroyImmediate(mesh);
            return seen;
        }

        private Vector2 Moved(Vector2 p)
        {
            float a = -spin * Mathf.Deg2Rad, x = p.x - 0.5f, y = p.y - 0.5f;
            return new Vector2((x * Mathf.Cos(a) - y * Mathf.Sin(a)) / squashX + 0.5f, (x * Mathf.Sin(a) + y * Mathf.Cos(a)) / squashY + 0.5f);
        }

        // (Only reads: no gallery is opened, so nothing is put right or written.)
        private static IEnumerable<(string, string)> Saved()
        {
            string root = FaceGallery.RootFolder;
            if (!Directory.Exists(root)) yield break;
            foreach (string profile in Directory.GetDirectories(root))
            {
                string faces = Path.Combine(profile, "Faces");
                if (!Directory.Exists(faces)) continue;
                foreach (string file in Directory.GetFiles(faces, "*.png")) yield return (Path.GetFileName(profile) + "/" + Path.GetFileNameWithoutExtension(file), file);
            }
        }
    }
}
