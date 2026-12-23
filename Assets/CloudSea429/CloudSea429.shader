// The kit rooms' sea of clouds under the floor (made by Codex, 2026-12-22; fitted to the game the same day): a flat sheet
// with baked cloud shading, moonlit blue when calm and dark in a fight (_Storm, set by CloudSea429).
// The camera's far plane is 40 m, so a flat sheet ends some 4 degrees under the horizon, with the sky's black under half
// showing over it (user 2026-12-22: "fix the dark band at the horizon"). So from _RiseFrom metres off the eyes it rises,
// a little over eye height at _RiseTo, and melts into the sky's glow just above the horizon. The risen part has the
// farthest depth, so it stays behind everything (the green path and its hallway go out through it). Its clouds are drawn
// where a flat sheet going on for ever would have them, so it looks like a far sea, not a wall.
// It draws after the sky (Transparent-450), just before the Floor Edge Fade (Transparent-400), and writes depth, so
// nothing under it shows. _Dim follows the green path's dark.
Shader "429/Rooms/CloudSea429"
{
 Properties
 {
  _Cloud ("Cloud relief", 2D) = "white" {}
  _Low ("Calm shadow", Color) = (.07,.09,.19,1)
  _High ("Calm peak", Color) = (.34,.40,.58,1)
  _Dark ("Storm shadow", Color) = (.025,.022,.058,1)
  _Rim ("Storm peak", Color) = (.23,.20,.32,1)
  _Storm ("Combat", Range(0,1)) = 0
  _Dim ("Brightness (set by Cloud Sea)", Range(0,1)) = 1
  _Scale ("Tile size", Float) = 28
  _RiseFrom ("Rises from (metres from the eyes)", Float) = 20
  _RiseTo ("Risen at (metres; under the 40 m far plane)", Float) = 35
  _Melt ("Melts into the sky up to (height over distance)", Range(.005,.2)) = .055
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-450" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass
  {
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Back ZWrite On ZTest LEqual
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_Cloud); SAMPLER(sampler_Cloud);
   CBUFFER_START(UnityPerMaterial)
   half4 _Low, _High, _Dark, _Rim;
   float _Storm, _Dim, _Scale, _RiseFrom, _RiseTo, _Melt;
   CBUFFER_END
   struct A { float4 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 pos:SV_POSITION; float flatY:TEXCOORD0; float3 world:TEXCOORD1;
              half3 low:TEXCOORD2; half3 high:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
   V vert(A i)
   {
    V o;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world = TransformObjectToWorld(i.pos.xyz);
    float3 eye = GetCameraPositionWS();
    float away = distance(o.world.xz,eye.xz);
    float rise = smoothstep(_RiseFrom,_RiseTo,away);
    o.world.y += max(0,eye.y + away*_Melt*1.2 - o.world.y)*rise;
    o.pos = TransformWorldToHClip(o.world);
    #if UNITY_REVERSED_Z
    o.pos.z = lerp(o.pos.z,0,saturate(rise*8));
    #else
    o.pos.z = lerp(o.pos.z,o.pos.w,saturate(rise*8));
    #endif
    o.flatY = TransformObjectToWorld(float3(0,0,0)).y;
    o.low = lerp(_Low.rgb,_Dark.rgb,_Storm)*_Dim;
    o.high = lerp(_High.rgb,_Rim.rgb,_Storm)*_Dim;
    return o;
   }
   half4 frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 eye = GetCameraPositionWS();
    float3 off = i.world - eye;
    float away = length(off.xz);
    // Where this look meets the flat sheet (1 = here, on the part that hasn't risen), 250 m at most.
    float drop = eye.y - i.flatY;
    float on = drop > .01 ? min(drop/max(-off.y,1e-4), max(1,250/max(.01,away))) : 1;
    float2 uv = TransformWorldToObject(float3(eye.x+off.x*on,i.flatY,eye.z+off.z*on)).xz / max(1.0,_Scale);
    half h = SAMPLE_TEXTURE2D(_Cloud,sampler_Cloud,uv).r;
    // Calmer far off, and gone just above the horizon.
    h = lerp(h,.55h,(half)smoothstep(30,150,away*on));
    half fade = 1.0h - (half)smoothstep(_Melt*.2,_Melt,off.y/max(.01,away));
    return half4(lerp(i.low,i.high,h),fade);
   }
   ENDHLSL
  }
 }
}
