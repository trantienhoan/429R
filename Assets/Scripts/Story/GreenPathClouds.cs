using System.Collections.Generic;
using Game.Rooms;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The sea of clouds under the green path (user 2026-12-25: "At the end of the green path, sea cloud is lost and only
    /// black floor is left, I want the sea cloud there"). The room's own sea ends with the room and goes black in the
    /// path's dark, so a run brings its own: one sheet under the whole hallway and 45 m round it, with the room's clouds at
    /// the same height and in the same place (they swap without a seam), and it keeps Clouds Left of its light when
    /// everything else goes dark. On the start rooftop, which has no sea, it comes up out of the black. It goes in the
    /// flash of the teleport. Only a look: no collider. Made by Green Path Run; Clouds in the Green Path Settings is its
    /// material (empty = none, as before).
    /// </summary>
    [DefaultExecutionOrder(600)] // after CloudSea429, which gives the Skydome's ground back when it hides
    public sealed class GreenPathClouds : MonoBehaviour
    {
        // How far it goes on round the hallway, the grid's step (metres; the shader bends it up to the horizon 20-35 m
        // from the eyes), and how far under the floor it lies without a room's sea to go by.
        private const float Round = 45f, Step = 2.5f, Under = 1.6f;
        private static readonly int DimId = Shader.PropertyToID("_Dim"), StormId = Shader.PropertyToID("_Storm");

        /// <summary>The path's clouds now (null: none). The room's own sea stays hidden while there are any.</summary>
        public static GreenPathClouds Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>The height of the clouds (world).</summary>
        public float SurfaceY => transform.position.y;

        /// <summary>How bright they are now (0..1), for tests.</summary>
        public float Bright { get; private set; }

        private MeshRenderer look;
        private Mesh mesh;
        private MaterialPropertyBlock block;
        private Renderer ground;
        private float left, shown, storm;

        /// <summary>The clouds under this hallway, as a part of the run (so the black behind leaves them alone).</summary>
        public static GreenPathClouds Make(Transform run, GreenHallway hall, Material clouds, float cloudsLeft)
        {
            if (run == null || hall == null || clouds == null) return null;
            CloudSea429 room = null;
            foreach (var s in FindObjectsByType<CloudSea429>(FindObjectsSortMode.None))
                if (room == null || Flat(s.transform.position - hall.transform.position) < Flat(room.transform.position - hall.transform.position)) room = s;
            var go = new GameObject("Green_Path_Clouds");
            go.transform.SetParent(run, false);
            if (room != null)
            {
                // Its clouds are drawn in its own space: the same space here, so they're the same clouds.
                go.transform.SetPositionAndRotation(room.transform.position, room.transform.rotation);
                go.transform.localScale = room.transform.lossyScale;
            }
            else go.transform.position = hall.transform.position + Vector3.down * Under;
            var made = go.AddComponent<GreenPathClouds>();
            made.left = Mathf.Clamp01(cloudsLeft);
            bool showing = room != null && room.TryGetComponent(out MeshRenderer sea) && sea.enabled;
            made.shown = showing ? 1f : 0f;
            made.storm = showing ? room.StormNow : 0f;
            made.Build(hall, clouds);
            Current = made;
            return made;
        }

        /// <summary>Gone, at once (in the teleport's flash).</summary>
        public void End()
        {
            if (Current == this) Current = null;
            if (look != null) look.enabled = false;
            ShowGround();
            Destroy(gameObject);
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).sqrMagnitude;

        private void Build(GreenHallway hall, Material clouds)
        {
            var out_ = hall.transform.forward;
            var side = hall.transform.right;
            var from = hall.transform.position - out_ * Round - side * Round;
            from.y = transform.position.y;
            int along = Mathf.CeilToInt((hall.Length + 2f * Round) / Step), across = Mathf.CeilToInt(2f * Round / Step);
            var points = new List<Vector3>((along + 1) * (across + 1));
            var corners = new List<int>(along * across * 6);
            for (int i = 0; i <= along; i++)
                for (int k = 0; k <= across; k++)
                {
                    points.Add(transform.InverseTransformPoint(from + out_ * (i * Step) + side * (k * Step)));
                    if (i == along || k == across) continue;
                    int a = i * (across + 1) + k, b = a + across + 1;
                    corners.Add(a); corners.Add(b); corners.Add(b + 1);
                    corners.Add(a); corners.Add(b + 1); corners.Add(a + 1);
                }
            mesh = new Mesh { name = "Green Path Clouds" };
            mesh.SetVertices(points);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateBounds();
            // (It rises to the horizon far off.)
            var box = mesh.bounds;
            box.Expand(new Vector3(0f, 24f, 0f));
            mesh.bounds = box;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            look = gameObject.AddComponent<MeshRenderer>();
            look.sharedMaterial = clouds;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            look.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            look.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            block = new MaterialPropertyBlock();
            Paint();
        }

        private void LateUpdate()
        {
            shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime / 2.5f);
            storm = Mathf.MoveTowards(storm, 0f, Time.deltaTime / 2.5f);
            HideGround();
            Paint();
        }

        private void Paint()
        {
            Bright = shown * Mathf.Lerp(1f, left, GreenPathDarkness.Darkness);
            block.SetFloat(DimId, Bright);
            block.SetFloat(StormId, storm * storm * (3f - 2f * storm));
            look.SetPropertyBlock(block);
        }

        // The Skydome's flat black ground would cover them (as in CloudSea429).
        private void HideGround()
        {
            if (ground == null)
            {
                var dome = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("Skydome");
                if (dome == null || dome.Value == null || !dome.Value.TryGetComponent(out Renderer flat)) return;
                if (!flat.enabled || flat.bounds.size.y > 0.5f || flat.bounds.max.y < transform.position.y) return;
                ground = flat;
            }
            if (ground.enabled) ground.enabled = false;
        }

        private void ShowGround()
        {
            if (ground != null) ground.enabled = true;
            ground = null;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            ShowGround();
            if (mesh != null) Destroy(mesh);
        }
    }
}
