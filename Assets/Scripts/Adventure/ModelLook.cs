using System.Collections.Generic;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Shows a prefab without what it does: only its meshes and materials, sized to fit, turning slowly. No scripts, FSMs,
    /// colliders, sounds or particles come along, so a bomb, a boss or a seed can stand next to a choice safely.
    /// </summary>
    public class ModelLook : MonoBehaviour
    {
        /// <summary>Degrees a second.</summary>
        public float Turn { get; set; } = 25f;

        private void Update() => transform.Rotate(0f, Turn * Time.unscaledDeltaTime, 0f, Space.Self);

        /// <summary>
        /// Makes one under Parent: its longest side is Size metres (below 0: that many times the prefab at scale 1, e.g. -0.5),
        /// its middle (or, standing, its foot) on the parent. Card: a flat thing leans back to show its face, and doesn't turn.
        /// Null when the prefab shows nothing.
        /// </summary>
        public static ModelLook Make(GameObject prefab, Transform parent, float size, bool standing = false, bool card = false)
        {
            if (prefab == null) return null;
            var root = prefab.transform.worldToLocalMatrix;
            var found = new List<(Mesh mesh, Material[] mats, Matrix4x4 at)>();
            var lower = new HashSet<Renderer>();
            foreach (var group in prefab.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = group.GetLODs();
                for (int i = 1; i < lods.Length; i++)
                    foreach (var r in lods[i].renderers)
                        if (r != null) lower.Add(r);
            }
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || lower.Contains(r) || !Shown(r.transform, prefab.transform)) continue;
                if (r is SkinnedMeshRenderer skin)
                {
                    if (skin.sharedMesh == null) continue;
                    // As it was bound: where its first bone stands now, times that bone's bind pose.
                    var bind = skin.sharedMesh.bindposes;
                    var bone = skin.bones.Length > 0 ? skin.bones[0] : null;
                    var at = bone != null && bind.Length > 0 ? bone.localToWorldMatrix * bind[0] : skin.transform.localToWorldMatrix;
                    found.Add((skin.sharedMesh, skin.sharedMaterials, root * at));
                }
                else if (r is MeshRenderer && r.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                    found.Add((filter.sharedMesh, r.sharedMaterials, root * r.transform.localToWorldMatrix));
            }
            if (found.Count == 0) return null;
            Bounds box = default;
            for (int i = 0; i < found.Count; i++)
            {
                var b = Turned(found[i].mesh.bounds, found[i].at);
                if (i == 0) box = b; else box.Encapsulate(b);
            }
            float longest = Mathf.Max(box.size.x, box.size.y, box.size.z);
            if (longest < 0.0001f) return null;

            var go = new GameObject(prefab.name + " Look");
            go.transform.SetParent(parent, false);
            float worldScale = Mathf.Max(0.00001f, parent != null ? parent.lossyScale.y : 1f);
            go.transform.localScale = Vector3.one * ((size < 0f ? -size : size / longest) / worldScale);
            var from = new Vector3(box.center.x, standing ? box.min.y : box.center.y, box.center.z);
            // Something flat (a mat, a sign lying down) shows its face, not its edge.
            bool flat = card && !standing && box.size.y < longest * 0.2f;
            var top = go.transform;
            if (flat)
            {
                top = new GameObject("Tilt").transform;
                top.SetParent(go.transform, false);
                top.localRotation = Quaternion.Euler(-65f, 0f, 0f);
            }
            foreach (var (mesh, mats, at) in found)
            {
                var part = new GameObject(mesh.name);
                part.transform.SetParent(top, false);
                part.transform.localPosition = at.GetPosition() - from;
                part.transform.localRotation = at.rotation;
                part.transform.localScale = at.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var look = part.AddComponent<MeshRenderer>();
                look.sharedMaterials = mats;
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                look.receiveShadows = false;
            }
            var made = go.AddComponent<ModelLook>();
            // (And doesn't turn its back.) Something thin from the front (the bow) shows its side.
            bool thin = card && !flat && box.size.x < longest * 0.25f && box.size.z > box.size.x * 1.5f;
            if (thin)
            {
                go.transform.localRotation = Quaternion.Euler(0f, 0f, -45f) * Quaternion.Euler(0f, 90f, 0f);
                go.transform.localScale *= 1.35f;
            }
            if (flat || thin) made.Turn = 0f;
            return made;
        }

        private static bool Shown(Transform t, Transform top)
        {
            for (; t != null && t != top; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        private static Bounds Turned(Bounds b, Matrix4x4 by)
        {
            var made = new Bounds(by.MultiplyPoint3x4(b.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                made.Encapsulate(by.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            return made;
        }
    }
}
