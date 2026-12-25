// Copy into Assets/Editor. This window only reads prefab assets.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FourTwentyNine.ArtReview
{
    public sealed class KitBrowser429 : EditorWindow
    {
        const string Bases = "Assets/Prefabs/Bases/";
        static readonly string[] Names = { "Rooftop_Base_Kit", "Bedroom_Kit_Base", "Livingroom_Kit_Base" };
        static readonly string[] Tabs = { "Rooftop", "Bedroom", "Living room" };
        static readonly string[] Builders = { "RooftopKitBaseMenu", "BedroomKitSetupMenu", "LivingroomKitSetupMenu" };
        class Row
        {
            public int kit;
            public string path;
            public Renderer renderer;
            public Mesh mesh;
            public Material[] slots;
        }
        readonly List<Row> rows = new List<Row>();
        readonly List<string> warnings = new List<string>();
        readonly Dictionary<Material, string> owners = new Dictionary<Material, string>();
        int tab;
        string query = "";
        Vector2 scroll;
        bool shared;
        [MenuItem("Tools/429 Game/Art/Kit Browser")]
        static void ShowWindow() => GetWindow<KitBrowser429>("429 Kits");
        void OnEnable() { RefreshRows(); }
        void OnProjectChange() { RefreshRows(); Repaint(); }
        void RefreshRows()
        {
            rows.Clear(); warnings.Clear(); owners.Clear();
            for (int i = 0; i < Names.Length; ++i)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(Bases + Names[i] + ".prefab");
                if (!root) { warnings.Add("Missing " + Names[i]); continue; }
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    Mesh m = r is SkinnedMeshRenderer skin ? skin.sharedMesh : (mf ? mf.sharedMesh : null);
                    string p = AnimationUtility.CalculateTransformPath(r.transform, root.transform);
                    rows.Add(new Row { kit=i, path=p, renderer=r, mesh=m, slots=r.sharedMaterials });
                }
            }
            foreach (var group in rows.SelectMany(row => row.slots.Where(m => m).Select(m => new { m, row.kit })).GroupBy(x => x.m))
                owners[group.Key] = string.Join(" / ", group.Select(x => Tabs[x.kit]).Distinct());
        }
        static void Link(string label, Object obj)
        {
            if (!obj) { EditorGUILayout.LabelField(label, "(none)"); return; }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, GUILayout.Width(85));
                if (GUILayout.Button(new GUIContent(obj.name, AssetDatabase.GetAssetPath(obj)), EditorStyles.linkLabel))
                { Selection.activeObject = obj; EditorGUIUtility.PingObject(obj); }
                if (GUILayout.Button("Copy path", GUILayout.Width(80))) EditorGUIUtility.systemCopyBuffer = AssetDatabase.GetAssetPath(obj);
            }
        }
        bool Shared(Material m) => m && owners.TryGetValue(m, out string kits) && kits.Contains(" / ");
        bool Match(Row row)
        {
            if (row.kit != tab || (shared && !row.slots.Any(Shared))) return false;
            if (string.IsNullOrEmpty(query)) return true;
            return row.path.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (row.mesh && row.mesh.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                row.slots.Any(m => m && m.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }
        void OnGUI()
        {
            int next = GUILayout.Toolbar(tab, Tabs);
            if (next != tab) { tab=next; scroll=Vector2.zero; }
            using (new EditorGUILayout.HorizontalScope())
            {
                query = EditorGUILayout.TextField(query);
                if (GUILayout.Button("Clear", GUILayout.Width(50))) { query=""; shared=false; }
                if (GUILayout.Button("Refresh", GUILayout.Width(70))) RefreshRows();
            }
            shared=EditorGUILayout.ToggleLeft("Shared materials across these three prefab assets only", shared);
            Link("Base", AssetDatabase.LoadAssetAtPath<GameObject>(Bases+Names[tab]+".prefab"));
            Link("Builder", AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/Rooms/Editor/"+Builders[tab]+".cs"));
            foreach (string s in warnings) EditorGUILayout.HelpBox(s, MessageType.Warning);
            EditorGUILayout.LabelField(rows.Count(Match) + " mesh renderers including inactive children");
            EditorGUILayout.HelpBox("Saved prefab data. Runtime swaps and property blocks may differ. Click a name to locate its asset.", MessageType.Info);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            foreach (Row row in rows)
            {
                if (!Match(row) || !row.renderer) continue;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(row.path,EditorStyles.wordWrappedLabel);
                    Link("Mesh",row.mesh);
                    for (int i=0;i<row.slots.Length;i++)
                    {
                        Material mat=row.slots[i];
                        Link("Material "+i,mat);
                        if (!mat) continue;
                        if (Shared(mat)) EditorGUILayout.LabelField("Shared by "+owners[mat],EditorStyles.boldLabel);
                        foreach (string prop in mat.GetTexturePropertyNames())
                        {
                            Texture t=mat.GetTexture(prop);
                            if (t) Link(prop,t);
                        }
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
#endif
