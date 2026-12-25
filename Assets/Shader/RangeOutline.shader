// The outline of the hammer waiting at an empty hand on gate 1's slime field (docs/429-Gate1-Winter-Range.md). One flat
// see-through colour that can still hide what's behind it (Hides On): the hammer's shape is drawn hardly tinted but hiding,
// then a slightly bigger one inside out, so only the line round it shows. Unlit, no fog (it's in the hand); single-pass VR.
Shader "429/Effects/Range Outline"
{
    Properties
    {
        _Color("Colour", Color) = (0.7, 1, 1, 0.8)
        [Toggle] _Hides("Hides What's Behind", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "RangeOutline"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite [_Hides]
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Hides;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return _Color;
            }
            ENDHLSL
        }
    }
}
