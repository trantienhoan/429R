// The clouds' soft bank over a kit room's floor edge (user 2026-12-22: clouds "higher than the floor to cover the black
// line but still be able to see the room's floor"). CloudSea429 builds the mesh round the floor and passes the sea's own
// colours; the shading uses the sea's texture at the same spot, so the bank runs into the sheet without a line.
// UV x = how solid: 0 on the floor, 1 from the edge out. Its inner side breaks up into wisps. Drawn after the Floor Edge
// Fade (Transparent-400), so it covers that black; no depth write. _Shore is the whole bank (0 while walls stand).
Shader "429/Rooms/CloudShore429"
{
 Properties
 {
  _Cloud ("Cloud relief", 2D) = "white" {}
  _Low ("Calm shadow (from the sea)", Color) = (.07,.09,.19,1)
  _High ("Calm peak (from the sea)", Color) = (.34,.40,.58,1)
  _Dark ("Storm shadow (from the sea)", Color) = (.025,.022,.058,1)
  _Rim ("Storm peak (from the sea)", Color) = (.23,.20,.32,1)
  _Storm ("Combat", Range(0,1)) = 0
  _Dim ("Brightness (set by Cloud Sea)", Range(0,1)) = 1
  _Shore ("Shown (set by Cloud Sea)", Range(0,1)) = 1
  _Scale ("Tile size (from the sea)", Float) = 28
  _Wisp ("Wisps along the inner side", Range(0,1)) = .7
  _WispScale ("Wisp tiling", Float) = 2.5
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-390" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass
  {
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off ZWrite Off ZTest LEqual
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_Cloud); SAMPLER(sampler_Cloud);
   CBUFFER_START(UnityPerMaterial)
   half4 _Low, _High, _Dark, _Rim;
   float _Storm, _Dim, _Shore, _Scale, _Wisp, _WispScale;
   CBUFFER_END
   struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 pos:SV_POSITION; float3 uv:TEXCOORD0;
              half3 low:TEXCOORD2; half3 high:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
   V vert(A i)
   {
    V o;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos = TransformObjectToHClip(i.pos.xyz);
    o.uv = float3(i.pos.xz / max(1.0,_Scale), i.uv.x);
    o.low = lerp(_Low.rgb,_Dark.rgb,_Storm)*_Dim;
    o.high = lerp(_High.rgb,_Rim.rgb,_Storm)*_Dim;
    return o;
   }
   half4 frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half h = SAMPLE_TEXTURE2D(_Cloud,sampler_Cloud,i.uv.xy).r;
    half w = SAMPLE_TEXTURE2D(_Cloud,sampler_Cloud,i.uv.xy*_WispScale).r;
    half solid = saturate(i.uv.z*(1.0h+_Wisp) - (1.0h-w)*_Wisp);
    solid = solid*solid*(3.0h-2.0h*solid);
    return half4(lerp(i.low,i.high,h),solid*_Shore);
   }
   ENDHLSL
  }
 }
}
