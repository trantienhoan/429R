// The kit rooms' soft floor edge (Floor Edge Fade; user 2026-12-09: "the floor is too sharp", picked "B: edge fade").
// Drawn on a thin band lying along the floor's outer edge and a short skirt hanging under it (FloorEdgeFade builds
// both): UV x = how dark that point is meant to be (1 at the rim and down the slab's side, 0 where the band ends on
// the floor and at the skirt's bottom), eased so no line shows where it starts. _Fade is the whole thing (1 while the
// walls are down, 0 while they stand; set per room). Alpha blended, unlit, takes the fog like the floor under it, drawn
// before the other see-through things (smoke, sparkles stay on top); single-pass VR.
Shader "429/Effects/Floor Edge Fade"
{
    Properties
    {
        _Color("Colour", Color) = (0, 0, 0, 1)
        _Fade("Fade (set by Floor Edge Fade)", Range(0, 1)) = 1
        _Curve("Hold Back (higher = darker only nearer the rim)", Range(0.5, 4)) = 1.4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-400"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FloorEdgeFade"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Fade;
                half _Curve;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float dark : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.dark = input.uv.x;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half t = saturate((half)input.dark);
                // Smooth at both ends: no line where the darkening starts, flat black at the rim.
                half a = t * t * (3.0h - 2.0h * t);
                a = pow(a, _Curve) * _Color.a * _Fade;
                half3 colour = MixFog(_Color.rgb, input.fogFactor);
                return half4(colour, a);
            }
            ENDHLSL
        }
    }
}
