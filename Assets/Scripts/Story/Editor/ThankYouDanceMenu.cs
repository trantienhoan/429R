using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Ending: Dancing Thank You Letters (user 2026-12-03: "animate those letters without rigging
    /// them ... When the player opens that chest: a big smoke appears; it makes the player high, with High Eyes on during
    /// that time; the text dances to the beat and thanks the player properly", then "remove the rig and animate new letter
    /// for them dance livelier, funnier, add high eye after the chest pop out a big green smoke").
    /// The end chest's banner (Prefabs/Items/Thank_You_GAME_OVER) was the user's FBX (Models/Bedroom_Stuffs/
    /// Thank_You_GAME_OVER.fbx): one skinned mesh with a bone per letter, popped in and spun by its animation. This menu:
    /// - cuts each letter out of the user's mesh as its own mesh (Models/Thank_You_Letters/*.asset: the same UVs, so the
    ///   same materials and atlas; its pivot in the bottom middle of the letter, front to the player);
    /// - puts them on the banner under "Dancing Letters" (laid out as the user made them), with Thank You Dance (the
    ///   letters dance to the song's beat) and Thank You High (big green smoke out of the chest, then the player is high
    ///   with High Eye until the banner goes);
    /// - takes the rig off: the banner becomes a plain prefab (no longer a copy of the FBX) without the bones (Armature),
    ///   the rigged mesh or the Animator. Its root keeps its id, so the end chests' Create Object still makes it. The FBX
    ///   itself is untouched; git restore the prefab to get the rigged banner back.
    /// The banner's FSM (song, CONGRATULATIONS, GO UP!, GAMEOVER) and fireworks are unchanged. Running it again rebuilds the
    /// letters from the FBX and keeps the numbers set on the two components. No scene change.
    /// </summary>
    public static class ThankYouDanceMenu
    {
        private const string Log = "[Thank You Dance]";
        private const string BannerPath = "Assets/Prefabs/Items/Thank_You_GAME_OVER.prefab";
        private const string FbxPath = "Assets/Models/Bedroom_Stuffs/Thank_You_GAME_OVER.fbx";
        private const string LetterFolder = "Assets/Models/Thank_You_Letters";
        private const string HolderName = "Dancing Letters";
        private const string ChestSmokePath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Five_Puffs.prefab";
        private const string WashSmokePath = "Assets/Prefabs/Effects/Smoke/Smoke_Puff_Burst_Out.prefab";
        private const string ThanksText = "THANKYOUFORPLAYING!";
        private const string GameOverText = "GAMEOVER!";
        // Letters further apart than this (metres, edge to edge) are in different words.
        private const float WordGap = 0.18f;

        [MenuItem("Tools/429 Game/Story/Ending: Dancing Thank You Letters")]
        public static void SetUp() => Debug.Log(Build());

        [MenuItem("Tools/429 Game/Story/Ending: Dancing Thank You Letters", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private class Piece
        {
            public string name;
            public Mesh mesh;
            public Material material;
            public Vector3 home;
            public float height;
            public float minX, maxX;
            public int word;
        }

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Log} Stop play mode first; nothing changed.";
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == BannerPath) return $"{Log} {BannerPath} is open in Prefab Mode: close it, then run this again.";
            string cut = CutLetters();
            if (!cut.StartsWith("OK")) return cut;
            return $"{cut.Substring(3)} {RemoveRig()} No scene change.";
        }

        private static string CutLetters()
        {
            var root = PrefabUtility.LoadPrefabContents(BannerPath);
            var preview = default(UnityEngine.SceneManagement.Scene);
            try
            {
                // The user's rigged mesh: on the banner while it still has its rig, else from the FBX itself.
                var skin = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var space = root.transform;
                if (skin == null)
                {
                    var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
                    if (fbx == null) return $"{Log} {BannerPath} has no rig and {FbxPath} isn't there; nothing changed.";
                    preview = EditorSceneManager.NewPreviewScene();
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, preview);
                    skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    space = model.transform;
                }
                if (skin == null || skin.sharedMesh == null) return $"{Log} No skinned mesh on {BannerPath} or in {FbxPath}; nothing changed.";
                var source = skin.sharedMesh;
                var bones = skin.bones;
                var vertices = source.vertices;
                var weights = source.boneWeights;
                if (weights.Length != vertices.Length) return $"{Log} The banner's mesh has no bone weights; nothing changed.";

                // The mesh as laid out in the banner (its bind pose), in the banner's space.
                var toRoot = space.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                var normals = source.normals;
                var tangents = source.tangents;
                var uv = new List<Vector2>();
                source.GetUVs(0, uv);

                // Letters: one per bone, its vertices and triangles (each vertex hangs on one bone).
                var groups = new Dictionary<int, List<int>>();
                for (int i = 0; i < vertices.Length; i++)
                {
                    int b = weights[i].boneIndex0;
                    if (!groups.TryGetValue(b, out var list)) groups[b] = list = new List<int>();
                    list.Add(i);
                }
                var materialOf = new Dictionary<int, int>();
                var trianglesOf = new Dictionary<int, List<int>>();
                for (int s = 0; s < source.subMeshCount; s++)
                {
                    var tris = source.GetTriangles(s);
                    for (int k = 0; k < tris.Length; k += 3)
                    {
                        int b = weights[tris[k]].boneIndex0;
                        if (!trianglesOf.TryGetValue(b, out var list)) trianglesOf[b] = list = new List<int>();
                        list.Add(tris[k]); list.Add(tris[k + 1]); list.Add(tris[k + 2]);
                        materialOf[b] = s;
                    }
                }

                // The words' own axes: along the words (from the first letter of the top line to its last), up, and
                // the way the player looks at them.
                var centres = new Dictionary<int, Vector3>();
                var lows = new Dictionary<int, Vector3>();
                var highs = new Dictionary<int, Vector3>();
                foreach (var g in groups)
                {
                    var lo = Vector3.positiveInfinity; var hi = Vector3.negativeInfinity;
                    foreach (int i in g.Value)
                    {
                        var p = toRoot.MultiplyPoint3x4(vertices[i]);
                        lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                    }
                    lows[g.Key] = lo; highs[g.Key] = hi; centres[g.Key] = (lo + hi) * 0.5f;
                }
                // The two lines: THANK YOU FOR PLAYING! over GAME OVER!.
                float middleY = (centres.Values.Max(c => c.y) + centres.Values.Min(c => c.y)) * 0.5f;
                var top = groups.Keys.Where(b => trianglesOf.ContainsKey(b) && centres[b].y >= middleY).ToList();
                var bottom = groups.Keys.Where(b => trianglesOf.ContainsKey(b) && centres[b].y < middleY).ToList();
                if (top.Count != ThanksText.Length || bottom.Count != GameOverText.Length)
                    return $"{Log} Expected {ThanksText.Length} + {GameOverText.Length} letters, found {top.Count} + {bottom.Count}; nothing changed.";
                // Reading order = the user's bone order (Bone = T ... Bone.018 = !; they popped in that order). Unity's
                // import mirrored x, so T is at +x and the words read from the banner's +z side (turned to the player).
                var byName = top.OrderBy(b => bones[b] != null ? bones[b].name : "", System.StringComparer.Ordinal).ToList();
                var along = centres[byName[byName.Count - 1]] - centres[byName[0]];
                along.y = 0f;
                var right = along.sqrMagnitude > 0.0001f ? along.normalized : Vector3.left;
                var up = Vector3.up;
                var look = Vector3.Cross(right, up);
                System.Func<Vector3, Vector3> toText = p => new Vector3(Vector3.Dot(p, right), Vector3.Dot(p, up), Vector3.Dot(p, look));

                var thanks = Cut(top, ThanksText, "Thank_You_Letter", groups, trianglesOf, materialOf, vertices, normals, tangents, uv, toRoot, toText, skin.sharedMaterials);
                var over = Cut(bottom, GameOverText, "Game_Over_Letter", groups, trianglesOf, materialOf, vertices, normals, tangents, uv, toRoot, toText, skin.sharedMaterials);
                Words(thanks);
                Words(over);

                // The pieces on the banner, as the user laid them out (the words' front to the banner's +z).
                var old = root.transform.Find(HolderName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var holder = new GameObject(HolderName).transform;
                holder.SetParent(root.transform, false);
                holder.localRotation = Quaternion.LookRotation(look, up);
                var thankLetters = Place(holder, thanks, skin);
                var overLetters = Place(holder, over, skin);

                var dance = root.GetComponent<ThankYouDance>();
                if (dance == null) dance = root.AddComponent<ThankYouDance>();
                dance.SetLetters(holder, thankLetters, overLetters, root.GetComponent<AudioSource>());

                var high = root.GetComponent<ThankYouHigh>();
                bool newHigh = high == null;
                if (newHigh) high = root.AddComponent<ThankYouHigh>();
                var so = new SerializedObject(high);
                if (so.FindProperty("chestSmoke").objectReferenceValue == null)
                    so.FindProperty("chestSmoke").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ChestSmokePath);
                if (so.FindProperty("washSmoke").objectReferenceValue == null)
                    so.FindProperty("washSmoke").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(WashSmokePath);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, BannerPath);
                AssetDatabase.SaveAssets();
                return $"OK {Log} {thanks.Count} + {over.Count} letters cut out to {LetterFolder} (words: {Describe(thanks)} / {Describe(over)}); " +
                       $"they dance on {BannerPath} (Thank You Dance{(newHigh ? ", Thank You High added" : ", Thank You High kept")}).";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
                if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        // The banner without its rig: a plain prefab (unpacked from the FBX), no bones, no rigged mesh, no Animator.
        // Saved over itself, its root keeps its id (tested 2026-12-03), so the chests' Create Object still points at it.
        private static string RemoveRig()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BannerPath);
            bool rigged = PrefabUtility.GetPrefabAssetType(asset) == PrefabAssetType.Variant
                          || asset.GetComponentInChildren<SkinnedMeshRenderer>(true) != null
                          || asset.GetComponentInChildren<Animator>(true) != null
                          || asset.transform.Find("Armature") != null;
            if (!rigged) return "The rig was already off.";
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long rootId);
            var removed = new List<string>();
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                if (PrefabUtility.IsPartOfPrefabInstance(copy))
                {
                    PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    removed.Add("made a plain prefab (no longer a copy of the FBX)");
                }
                foreach (var skin in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (skin.gameObject == copy) Object.DestroyImmediate(skin);
                    else Object.DestroyImmediate(skin.gameObject);
                    removed.Add("rigged mesh removed");
                }
                var armature = copy.transform.Find("Armature");
                if (armature != null)
                {
                    int bones = armature.GetComponentsInChildren<Transform>(true).Length - 1;
                    Object.DestroyImmediate(armature.gameObject);
                    removed.Add($"bones removed (Armature, {bones})");
                }
                foreach (var animator in copy.GetComponentsInChildren<Animator>(true))
                {
                    Object.DestroyImmediate(animator);
                    removed.Add("Animator removed");
                }
                PrefabUtility.SaveAsPrefabAsset(copy, BannerPath, out bool saved);
                if (!saved) return "Taking the rig off FAILED (not saved).";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            asset = AssetDatabase.LoadAssetAtPath<GameObject>(BannerPath);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out guid, out long nowId);
            string link = nowId == rootId
                ? "Its root kept its id, so the end chests still make it."
                : $"WARNING: its root id changed ({rootId} -> {nowId}): the end chests' Create Object must point at it again.";
            return $"Rig off: {string.Join(", ", removed)}. {link}";
        }

        // Each bone's letter as its own mesh: in the words' axes, its pivot in the bottom middle; saved (or updated in place).
        private static List<Piece> Cut(List<int> bonesOfLine, string text, string prefix, Dictionary<int, List<int>> groups,
            Dictionary<int, List<int>> trianglesOf, Dictionary<int, int> materialOf, Vector3[] vertices, Vector3[] normals,
            Vector4[] tangents, List<Vector2> uv, Matrix4x4 toRoot, System.Func<Vector3, Vector3> toText, Material[] materials)
        {
            if (!AssetDatabase.IsValidFolder(LetterFolder)) AssetDatabase.CreateFolder("Assets/Models", Path.GetFileName(LetterFolder));
            var ordered = bonesOfLine.OrderBy(b =>
            {
                float sum = 0f;
                foreach (int i in groups[b]) sum += toText(toRoot.MultiplyPoint3x4(vertices[i])).x;
                return sum / groups[b].Count;
            }).ToList();
            var pieces = new List<Piece>();
            for (int n = 0; n < ordered.Count; n++)
            {
                int b = ordered[n];
                var used = groups[b];
                var index = new Dictionary<int, int>();
                var v = new List<Vector3>(); var nm = new List<Vector3>(); var tg = new List<Vector4>(); var tx = new List<Vector2>();
                var lo = Vector3.positiveInfinity; var hi = Vector3.negativeInfinity;
                foreach (int i in used)
                {
                    var p = toText(toRoot.MultiplyPoint3x4(vertices[i]));
                    index[i] = v.Count;
                    v.Add(p);
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                    if (normals.Length == vertices.Length) nm.Add(toText(toRoot.MultiplyVector(normals[i])).normalized);
                    if (tangents.Length == vertices.Length)
                    {
                        var t = toText(toRoot.MultiplyVector(new Vector3(tangents[i].x, tangents[i].y, tangents[i].z))).normalized;
                        tg.Add(new Vector4(t.x, t.y, t.z, tangents[i].w));
                    }
                    if (uv.Count == vertices.Length) tx.Add(uv[i]);
                }
                var pivot = new Vector3((lo.x + hi.x) * 0.5f, lo.y, (lo.z + hi.z) * 0.5f);
                for (int k = 0; k < v.Count; k++) v[k] -= pivot;
                var tris = trianglesOf.TryGetValue(b, out var tl) ? tl.Select(i => index[i]).ToArray() : new int[0];

                char c = n < text.Length ? text[n] : '?';
                string label = c == '!' ? "Mark" : c.ToString();
                string name = $"{prefix}_{n + 1:00}_{label}";
                string path = $"{LetterFolder}/{name}.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool made = mesh == null;
                if (made) mesh = new Mesh();
                mesh.Clear();
                mesh.name = name;
                mesh.SetVertices(v);
                if (nm.Count == v.Count) mesh.SetNormals(nm);
                if (tg.Count == v.Count) mesh.SetTangents(tg);
                if (tx.Count == v.Count) mesh.SetUVs(0, tx);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                if (nm.Count != v.Count) mesh.RecalculateNormals();
                if (made) AssetDatabase.CreateAsset(mesh, path);
                else EditorUtility.SetDirty(mesh);

                int sub = materialOf.TryGetValue(b, out var s) ? s : 0;
                pieces.Add(new Piece
                {
                    name = $"Letter_{n + 1:00}_{label}",
                    mesh = mesh,
                    material = sub < materials.Length ? materials[sub] : null,
                    home = pivot,
                    height = hi.y - lo.y,
                    minX = lo.x,
                    maxX = hi.x,
                });
            }
            return pieces;
        }

        // Words: a gap wider than Word Gap starts a new one.
        private static void Words(List<Piece> pieces)
        {
            int word = 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (i > 0 && pieces[i].minX - pieces[i - 1].maxX > WordGap) word++;
                pieces[i].word = word;
            }
        }

        private static string Describe(List<Piece> pieces)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < pieces.Count; i++)
            {
                if (i > 0 && pieces[i].word != pieces[i - 1].word) sb.Append(' ');
                var n = pieces[i].name;
                sb.Append(n.EndsWith("Mark") ? "!" : n.Substring(n.Length - 1));
            }
            return sb.ToString();
        }

        private static ThankYouDance.Letter[] Place(Transform holder, List<Piece> pieces, SkinnedMeshRenderer skin)
        {
            var letters = new ThankYouDance.Letter[pieces.Count];
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                var go = new GameObject(p.name);
                go.transform.SetParent(holder, false);
                go.transform.localPosition = p.home;
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                var look = go.AddComponent<MeshRenderer>();
                look.sharedMaterial = p.material;
                look.shadowCastingMode = ShadowCastingMode.Off;
                look.receiveShadows = skin.receiveShadows;
                look.lightProbeUsage = skin.lightProbeUsage;
                look.reflectionProbeUsage = skin.reflectionProbeUsage;
                look.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                letters[i] = new ThankYouDance.Letter { piece = go.transform, home = p.home, height = p.height, word = p.word };
            }
            return letters;
        }
    }
}
