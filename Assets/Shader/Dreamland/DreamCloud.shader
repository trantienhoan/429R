// Dreamland's clouds: one cheap opaque unlit surface. Lavender in the hollows, white on the tops (the mesh's colour red = how high),
// melting into the fog's colour far off. No texture, no blending.
Shader "429/Dreamland/Cloud"
{
    Properties
    {
        _Low ("Shadow", Color) = (0.55,0.5,0.78,1)
        _High ("Top", Color) = (0.95,0.95,1,1)
        _Rim ("Light from above", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Low, _High;
        half _Rim;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 p : SV_POSITION; half2 s : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
        V vert (A i)
        {
            V o;
            UNITY_SETUP_INSTANCE_ID(i);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 w = TransformObjectToWorld(i.p.xyz);
            o.p = TransformWorldToHClip(w);
            half up = TransformObjectToWorldNormal(i.n).y * 0.5 + 0.5;
            // The scene's linear fog, whatever fog keywords the build kept.
            float dist = distance(w, GetCameraPositionWS());
            o.s = half2(saturate(lerp(i.c.r, i.c.r * up + up * 0.25, _Rim)), saturate(dist * unity_FogParams.z + unity_FogParams.w));
            return o;
        }
        half4 frag (V i) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            return half4(lerp(unity_FogColor.rgb, lerp(_Low.rgb, _High.rgb, i.s.x), i.s.y), 1);
        }
        half4 none (V i) : SV_Target { return 0; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment none
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
