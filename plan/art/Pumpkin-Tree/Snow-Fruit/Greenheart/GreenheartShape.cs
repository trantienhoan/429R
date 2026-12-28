using System;
using V = System.Numerics.Vector3;

namespace Game.Story
{
    // All distances relative to the radius. Emit flat, two-sided, vertex-coloured facets.
    public static class GreenheartShape
    {
        static float S(float a,float b,float t) {
            float x = Math.Max(0,Math.Min(1,(t-a)/(b-a)));
            return x*x*(3-2*x);
        }
        static V Rad(float a) => new V((float)Math.Sin(a),0,(float)Math.Cos(a));
        static readonly V Y=V.UnitY;
        public delegate void Face(V a,V b,V c,int rgb);
        public static void Build(Face put,float size,float bloom,float phase) {
            float bud=S(.19f,.37f,size);
            float lift=S(.201f,.237f,size)*(1-S(.39f,.57f,size));
            for(int i=0;i<10 && lift>0;i++){
                float t=(phase*.84f+i*.1f)%1f;
                V r=Rad(5*t+phase*2+i%2*3.14f);
                Star(put,r*(.25f+.44f*t)-Y*(.74f+3.12f*(1-t)*lift),V.Cross(Y,r),r,.18f*lift);
            }
            float open=S(.54f,.95f,size)*.42f+.58f*S(0,.64f,bloom);
            for(int i=0;i<8;i++){
                float a=i*.78539816f+.17f;
                V r=Rad(a),w=Rad(a+1.5707963f);
                float reach=(i%2==0?1f:.82f);
                V root=-Y*.87f+r*.27f;
                V tip=r*(.98f+.52f*open)*reach+Y*(.32f-.44f*open);
                if(i%2!=0)tip-=Y*.27f;
                V mid=r*(.99f+.10f*open)-Y*.49f;
                V ridge=mid+r*.12f+Y*.08f;
                tip=V.Lerp(root,tip,bud);ridge=V.Lerp(root,ridge,bud);mid=V.Lerp(root,mid,bud);
                V left=mid-w*(.35f*bud),right=mid+w*(.35f*bud);
                put(root,left,ridge,0x146455);put(root,ridge,right,0x0b433f);
                put(left,tip,ridge,0x50df94);put(right,ridge,tip,0x1bab76);
                V vein=ridge+r*.012f;
                put(root,vein-w*.034f,vein+w*.034f,0xffb640);
                put(vein-w*.034f,tip+r*.011f,vein+w*.034f,0xffeb92);
                V cap=V.Lerp(tip,ridge,.24f)+r*.02f;
                put(cap,V.Lerp(tip,left,.22f)+r*.017f,tip+r*.017f,0xf5ffff);
                put(cap,tip+r*.017f,V.Lerp(tip,right,.22f)+r*.017f,0xa2ebff);
            }
            // Six seeds spiral toward the growing shell, then disappear into it.
            for(int i=0;i<6;i++){
                float t=S(.20f,.72f+.046f*i,size);
                float k=(1-S(.78f,1,t))*S(.196f,.26f,size);
                if(k<.001f)continue;
                float a=phase*1.55f+i*1.04719755f;
                V r=Rad(a),w=Rad(a+1.5707963f);
                V c=r*(1.03f+2.7f*(1-t))+Y*(.42f+.66f*(float)Math.Sin(phase*2+i));
                Star(put,c,w,r,.22f*k);
            }
            if(bloom>=0){
                float k=S(0,.21f,bloom)*(1-S(.42f,1.15f,bloom));
                for(int i=0;i<12 && k>0;i++){
                    V r=Rad(i*.5235988f);
                    Star(put,r*(.97f+1.7f*bloom)+Y*(.2f+bloom*(1.25f+i%3)-1.6f*bloom*bloom),V.Cross(Y,r),r,.125f*k);
                }
            }
        }
        static void Star(Face put,V c,V w,V r,float d){
            V u=Y*d,a=w*d*.55f,b=r*d*.55f;
            for(int j=0;j<4;j++){
                put(c+u,c+a,c+b,j%2==0?0xfff8ac:0xedffeb);
                put(c-u,c+b,c+a,j%2==0?0x82ff96:0x36d7ad);
                var t=a;a=b;b=-t;
            }
        }
    }
}
