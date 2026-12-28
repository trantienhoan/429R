Shader "429/Rooms/CloudSea429"
{
 Properties
 {
  _Cloud ("Cloud relief", 2D) = "white" {}
  _Low ("Calm shadow", Color) = (.53,.59,.80,1)
  _High ("Calm peak", Color) = (1,.975,.94,1)
  _Dark ("Storm shadow", Color) = (.025,.022,.058,1)
  _Rim ("Storm peak", Color) = (.23,.20,.32,1)
  _Storm ("Combat", Range(0,1)) = 0
  _Scale ("Tile size", Float) = 28
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+490" "RenderType"="Opaque" }
  Pass
  {
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Back ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_Cloud); SAMPLER(sampler_Cloud);
   CBUFFER_START(UnityPerMaterial)
   half4 _Low, _High, _Dark, _Rim;
   float _Storm, _Scale;
   CBUFFER_END
   struct A { float4 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1;
              half3 low:TEXCOORD2; half3 high:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
   V vert(A i)
   {
    V o;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos = TransformObjectToHClip(i.pos.xyz);
    o.local = i.pos.xz;
    o.uv = i.pos.xz / max(1.0,_Scale);
    o.low = lerp(_Low.rgb,_Dark.rgb,_Storm);
    o.high = lerp(_High.rgb,_Rim.rgb,_Storm);
    return o;
   }
   half4 frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half h = SAMPLE_TEXTURE2D(_Cloud,sampler_Cloud,i.uv).r;
    half fade = 1.0h - smoothstep(900.0,4096.0,dot(i.local,i.local));
    return half4(lerp(i.low,i.high,h)*fade,1);
   }
   ENDHLSL
  }
 }
}
