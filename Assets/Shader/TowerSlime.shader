// The Last Tower's slimes (2026-12-28): the same picture, faces and crown as 429/Slime Lit, but a whole crowd in one draw. What
// each one has of its own comes with it: Paint (its colour, and in A which of the 8 drawings its face shows) and Look (the
// crown on or off, white from a hit, burning, and its weak spot shining). One light, the light all round, a shine and the fog:
// no other lights and no reflections, for Quest. Drawn by Tower Crowd with Render Mesh Instanced.
Shader "429/Tower Slime"
{
    Properties
    {
        [MainTexture] _BaseMap("Paint (RGB), takes the colour (A)", 2D) = "white" {}
        [NoScaleOffset] _EmissionMap("Glow Map", 2D) = "black" {}
        [HDR] _EmissionColor("Glow Colour", Color) = (1.6, 1.6, 1.6, 1)
        _PaintGlow("Paint Glow", Range(0, 1)) = 0.14
        _Shine("Shine", Range(0, 2)) = 0.7
        [HDR] _FireColour("Burning", Color) = (2.2, 0.75, 0.12, 1)
        [HDR] _WeakColour("Weak spot", Color) = (2.4, 1.7, 0.35, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _EmissionColor;
            half4 _FireColour;
            half4 _WeakColour;
            half _PaintGlow;
            half _Shine;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(Each)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Paint)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Look)
        UNITY_INSTANCING_BUFFER_END(Each)

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_EmissionMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float2 face : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // (The crown's all in one point, nothing to draw, when it isn't worn.)
        float3 PlaceOf(Attributes input, float crown)
        {
            return input.positionOS.xyz * (input.face.x < -0.5 && crown < 0.5 ? 0.0 : 1.0);
        }

        float2 PictureOf(Attributes input, float which)
        {
            float2 next = max(input.face, 0.0);
            float row = floor(which * 0.25 + 0.01);
            return input.uv + float2((which - 4.0 * row) * next.x, -row * next.y);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 paint : TEXCOORD3;
                half4 look : TEXCOORD4;
                half fog : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float4 paint = UNITY_ACCESS_INSTANCED_PROP(Each, _Paint);
                float4 look = UNITY_ACCESS_INSTANCED_PROP(Each, _Look);
                float3 positionWS = TransformObjectToWorld(PlaceOf(input, look.x));
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv.xy = TRANSFORM_TEX(PictureOf(input, paint.a), _BaseMap);
                // (Its weak spot: the crown where there is one, else the face.)
                output.uv.z = look.x > 0.5 ? step(input.face.x, -0.5) : step(0.001, input.face.x);
                output.paint = half4(paint.rgb, 1.0);
                output.look = half4(look);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy);
                half mask = tex.a;
                half3 albedo = tex.rgb * lerp(half3(1.0, 1.0, 1.0), input.paint.rgb, mask);
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lit = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation * sun.distanceAttenuation;
                half3 round = SampleSH(normal);
                half shine = pow(saturate(dot(normal, normalize(sun.direction + view))), 48.0) * _Shine * mask;
                half rim = pow(1.0 - saturate(dot(normal, view)), 3.0);
                half3 colour = albedo * (sun.color * lit + round) + sun.color * (shine * sun.shadowAttenuation) + round * input.paint.rgb * (rim * 0.45);
                colour += SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv.xy).rgb * _EmissionColor.rgb + albedo * (mask * _PaintGlow);
                // Burning: hot from below and round its edge. Hit: white for a moment. Its weak spot shines.
                half flicker = 0.75 + 0.25 * sin(_Time.y * 17.0 + input.positionWS.y * 14.0 + input.positionWS.x * 5.0);
                colour = lerp(colour, _FireColour.rgb * flicker, input.look.z * saturate(0.25 + rim * 1.3));
                colour += _WeakColour.rgb * (input.look.w * input.uv.z * 0.55);
                colour = lerp(colour, half3(1.25, 1.25, 1.25), input.look.y);
                colour = MixFog(colour, input.fog);
                return half4(colour, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float4 look = UNITY_ACCESS_INSTANCED_PROP(Each, _Look);
                float3 positionWS = TransformObjectToWorld(PlaceOf(input, look.x));
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, TransformObjectToWorldNormal(input.normalOS), _LightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 ShadowFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            DepthVaryings DepthVert(Attributes input)
            {
                DepthVaryings output = (DepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float4 look = UNITY_ACCESS_INSTANCED_PROP(Each, _Look);
                output.positionCS = TransformObjectToHClip(PlaceOf(input, look.x));
                return output;
            }

            half DepthFrag(DepthVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
