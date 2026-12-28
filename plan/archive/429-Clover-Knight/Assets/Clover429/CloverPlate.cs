using UnityEngine;
using UnityEngine.UI;

namespace Clover429
{
    // One flat, convex, faceted plate. Clockwise outline in normalized local space.
    public sealed class CloverPlate : MaskableGraphic
    {
        public bool shield;
        static readonly Vector2[] Shield = {
            new Vector2(0,.83f),new Vector2(.36f,.93f),new Vector2(.5f,1),
            new Vector2(.64f,.93f),new Vector2(1,.83f),new Vector2(.97f,.22f),
            new Vector2(.86f,.12f),new Vector2(.5f,0),new Vector2(.14f,.12f),
            new Vector2(.03f,.22f)
        };
        static readonly Vector2[] Key = {
            new Vector2(0,.78f),new Vector2(.045f,1),new Vector2(.955f,1),new Vector2(1,.78f),
            new Vector2(1,.22f),new Vector2(.955f,0),new Vector2(.045f,0),new Vector2(0,.22f)
        };
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            var shape = shield ? Shield : Key;
            vh.AddVert(r.center, color, Vector2.zero);
            for (int i=0; i<shape.Length; i++)
            {
                var p=shape[i];
                var tint=Color.Lerp(new Color(.71f,.75f,.79f),Color.white,p.y);
                vh.AddVert(r.min + Vector2.Scale(p,r.size),color*tint,Vector2.zero);
            }
            for (int i=0;i<shape.Length;i++) vh.AddTriangle(0,i+1,1+(i+1)%shape.Length);
        }
    }
}
