using UnityEngine;
using System.Collections.Generic;
using V = System.Numerics.Vector3;

namespace Game.Story
{
    [DefaultExecutionOrder(250)]
    [RequireComponent(typeof(ShellGrows))]
    [DisallowMultipleComponent]
    public sealed class GreenheartBloom : MonoBehaviour
    {
        [SerializeField] MeshRenderer shell = null;
        [SerializeField] Material facets = null;
        Mesh mesh;
        MeshRenderer view;
        Renderer core;
        SphereCollider ball;
        ShellGrows growth;
        float start, burst;
        bool settled;
        readonly List<Vector3> positions = new List<Vector3>(768);
        readonly List<Color32> colors = new List<Color32>(768);
        readonly List<int> indices = new List<int>(768);
        GreenheartShape.Face emit;

        void Awake()
        {
            if (!facets || !shell || !shell.TryGetComponent(out ball) ||
                !TryGetComponent(out core) || !TryGetComponent(out growth))
            {
                Debug.LogWarning("Greenheart needs the shell renderer, sphere collider, core and material.",this);
                enabled=false;
                return;
            }
            emit=Triangle;
            var child=new GameObject("Greenheart Bloom");
            child.layer=gameObject.layer;
            child.transform.SetParent(transform,false);
            mesh=new Mesh { name="Greenheart petals" };
            mesh.MarkDynamic();
            child.AddComponent<MeshFilter>().sharedMesh=mesh;
            view=child.AddComponent<MeshRenderer>();
            view.enabled=false;
            view.sharedMaterial=facets;
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows=false;
        }
        void OnEnable() { start=Time.time; burst=-1; settled=false; }
        void OnDisable() { if(view) view.enabled=false; }
        void OnDestroy() { if(view) Destroy(view.gameObject); if(mesh) Destroy(mesh); }
        void Triangle(V a,V b,V c,int rgb)
        {
            var col=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            Add(a,col); Add(b,col); Add(c,col);
        }
        void Add(V v,Color32 col)
        {
            indices.Add(positions.Count);
            positions.Add(new Vector3(v.X,v.Y,v.Z));
            colors.Add(col);
        }
        void LateUpdate()
        {
            if (!view) return;
            bool intact=shell && ball && shell.enabled && shell.gameObject.activeInHierarchy;
            float size=intact ? growth.Share : 1f;
            if (intact) { burst=-1; settled=false; }
            if ((intact && size<=.2f) || (!intact && !core.enabled)) { view.enabled=false; return; }
            if (!intact && burst<0) burst=Time.time;
            float elapsed=intact ? -1 : Time.time-burst;
            var t=view.transform;
            var center=intact ? ball.transform.TransformPoint(ball.center) : core.bounds.center;
            float radius=intact ? ball.radius*Mathf.Abs(ball.transform.lossyScale.x) : core.bounds.extents.y;
            t.SetPositionAndRotation(center,Quaternion.identity);
            t.localScale=Vector3.one;
            t.localScale=Vector3.one*(radius/Mathf.Max(.00001f,Mathf.Abs(t.lossyScale.x)));
            view.enabled=true;
            if (settled) return;
            positions.Clear(); colors.Clear(); indices.Clear();
            GreenheartShape.Build(emit,size,elapsed,Time.time-start);
            mesh.Clear();
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0,true);
            settled=elapsed>=1.15f;
        }
    }
}
