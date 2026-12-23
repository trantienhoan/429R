// Dreamland's sky: a soft gradient, a few twinkling stars and one large moon, all in the skybox (nothing to sort, right for both eyes).
Shader "429/Dreamland/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.1,0.1,0.3,1)
        _Mid ("Middle", Color) = (0.25,0.22,0.5,1)
        _Horizon ("Horizon (= the fog)", Color) = (0.45,0.4,0.65,1)
        _MidAt ("Middle's height", Range(0.02,0.9)) = 0.25
        _Stars ("Stars", Range(0,1)) = 0.6
        _StarSize ("Star size", Range(0.02,0.3)) = 0.09
        _MoonDir ("Moon direction", Vector) = (0.35,0.4,0.85,0)
        _MoonColor ("Moon", Color) = (1,0.97,0.85,1)
        _MoonShade ("Moon's spots", Color) = (0.86,0.82,0.72,1)
        _MoonSize ("Moon size (radians)", Range(0.02,0.4)) = 0.13
        _Halo ("Halo", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off ZClip False
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Top, _Mid, _Horizon, _MoonColor, _MoonShade;
            float4 _MoonDir;
            half _MidAt, _Stars, _StarSize, _Halo;
            float _MoonSize;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert (A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = TransformObjectToHClip(i.p.xyz);
                o.d = i.p.xyz;
                return o;
            }
            float3 Hash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }
            half4 frag (V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.d);
                half h = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0, _MidAt, h));
                c = lerp(c, _Top.rgb, smoothstep(_MidAt, 1, h));
                // Stars: one in some of the cells of a grid over the sky.
                float3 g = d * 34;
                float3 cell = floor(g);
                float3 r = Hash(cell + 50);
                float dist = length(g - cell - 0.25 - 0.5 * r.yzx);
                half star = step(0.8, r.x) * (1 - smoothstep(0, _StarSize * (0.7 + r.y), dist));
                star *= 0.65 + 0.35 * sin(_Time.y * (0.6 + r.z * 1.5) + r.y * 40);
                c += star * _Stars * smoothstep(0.03, 0.3, h) * half3(1, 0.96, 0.86);
                // The moon, with a few round spots.
                float3 m = normalize(_MoonDir.xyz);
                float a = acos(clamp(dot(d, m), -1, 1));
                float3 u = normalize(cross(float3(0, 1, 0), m)), v = cross(m, u);
                float2 q = float2(dot(d, u), dot(d, v)) / _MoonSize;
                half disc = 1 - smoothstep(0.98, 1.02, a / _MoonSize);
                half spots = 5 - smoothstep(0.2, 0.24, length(q - float2(-0.35, 0.3))) - smoothstep(0.13, 0.17, length(q - float2(0.3, 0.45)))
                               - smoothstep(0.26, 0.3, length(q - float2(0.28, -0.25))) - smoothstep(0.09, 0.13, length(q - float2(-0.42, -0.35)))
                               - smoothstep(0.06, 0.1, length(q - float2(-0.02, -0.68)));
                half halo = _Halo * exp(-max(0, a / _MoonSize - 1) * 1.6);
                c += _MoonColor.rgb * halo * (1 - disc);
                c = lerp(c, lerp(_MoonColor.rgb, _MoonShade.rgb, saturate(spots)), disc);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
