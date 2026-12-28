Shader "429/Greenheart Facets" {
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Cull Off
   ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct InputVertex {
    float4 vertex : POSITION;
    half4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct OutputVertex {
    float4 pos : SV_POSITION;
    half4 color : COLOR;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   OutputVertex vert(InputVertex v) {
    OutputVertex o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(OutputVertex,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.color=v.color;
    #ifndef UNITY_COLORSPACE_GAMMA
     o.color.rgb=GammaToLinearSpace(o.color.rgb);
    #endif
    return o;
   }
   half4 frag(OutputVertex i) : SV_Target { return i.color; }
   ENDCG
  }
 }
}
