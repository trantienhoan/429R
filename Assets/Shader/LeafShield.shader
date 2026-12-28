// The tree's leaf shield over the Knight (Game.Adventure.LeafShield, 2026-12-28): a big clover of light, drawn from inside.
// One see-through layer, unlit, no fog, single-pass VR. The mesh comes in pieces, so everything it does is done here in one
// draw: the leaves open from the middle out, a ripple runs from where the fist lands, the seams between the pieces light up
// as cracks, and the pieces fly outward, away from the Knight.
// uv0: across the leaf (-1..1), along it (0..1), metres from its middle rib, metres from its rim. uv1: the place in the
// three-cornered piece (two of its three shares), the piece's own chance number, the leaf's number / 4. uv2: its middle.
Shader "429/Effects/Leaf Shield"
{
    Properties
    {
        _Leaf("Leaf Colour", Color) = (0.2, 0.75, 0.25, 1)
        _Line("Ribs And Rim", Color) = (0.75, 1, 0.6, 1)
        _Opacity("Leaf Opacity", Range(0, 1)) = 0.16
        _Glow("Line Brightness", Range(0, 2)) = 0.85
        _Rib("Rib Width (metres)", Range(0.002, 0.1)) = 0.02
        _Rim("Rim Width (metres)", Range(0.002, 0.1)) = 0.03
        [HideInInspector] _Open("Open", Float) = 0
        [HideInInspector] _Fade("Faded", Float) = 0
        [HideInInspector] _Hit("Hit From, Seconds Since", Vector) = (0, 1, 0, -1)
        [HideInInspector] _Crack("Cracked", Float) = 0
        [HideInInspector] _Burst("Seconds Since It Broke", Float) = -1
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
            Name "LeafShield"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Leaf;
                half4 _Line;
                half _Opacity;
                half _Glow;
                half _Rib;
                half _Rim;
                // Set by the script: open 0..1, faded out 0..1, where the fist landed (and seconds since, below 0: not yet),
                // cracked 0..1, seconds since it broke (below 0: whole).
                float _Open;
                float _Fade;
                float4 _Hit;
                float _Crack;
                float _Burst;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float3 uv2 : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                half3 light : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Turn(float3 p, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return p * c + cross(axis, p) * s + axis * dot(axis, p) * (1.0 - c);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 pos = input.positionOS.xyz;
                float3 away = normalize(pos), out_ = normalize(input.uv2);
                // The cracks start where the fist landed.
                half late = (half)(saturate((1.0 - dot(out_, _Hit.xyz)) * 0.55) * 0.7 + input.uv1.z * 0.3);
                float wave = 0.0;
                if (_Hit.w >= 0.0)
                {
                    // The ring runs over the dome; behind it everything trembles a moment.
                    float far = acos(clamp(dot(away, _Hit.xyz), -1.0, 1.0)) - _Hit.w * 6.5;
                    wave = exp(-far * far * 16.0) * exp(-_Hit.w * 1.3);
                    float tremble = far < 0.0 ? sin(_Hit.w * 70.0 + input.uv1.z * 6.0) * exp(-_Hit.w * 5.0) : 0.0;
                    pos -= away * (wave * 0.13 + tremble * 0.018);
                }
                half fade = 1.0h - _Fade;
                if (_Burst >= 0.0)
                {
                    float3 middle = input.uv2;
                    float mine = input.uv1.z;
                    float age = max(0.0, _Burst - 0.05 * mine);
                    float left = saturate(1.0 - age / (0.65 + 0.45 * mine));
                    float3 axis = normalize(float3(mine - 0.5, frac(mine * 7.3) - 0.5, frac(mine * 13.7) - 0.5) + 0.001);
                    pos = Turn(pos - middle, axis, age * (4.0 + 7.0 * frac(mine * 5.1))) * lerp(0.55, 1.15, left) + middle
                        + out_ * ((3.2 + 3.4 * mine) * (1.0 - exp(-2.4 * age)) / 2.4) + float3(0.0, 1.1 * age - 3.2 * age * age, 0.0);
                    fade *= left;
                }
                output.positionCS = TransformObjectToHClip(pos);
                output.uv0 = input.uv0;
                output.uv1 = input.uv1;
                output.light = half3(wave, fade, saturate((_Crack * 1.3 - late) * 4.0));
                return output;
            }

            half Stroke(float far, float width)
            {
                float soft = max(fwidth(far), 0.0005);
                return (half)(1.0 - smoothstep(width - soft, width + soft, far));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float along = input.uv0.y;
                // It opens from the middle out, one leaf a breath after the other, its edge bright.
                float edge = _Open * 1.55 - input.uv1.w * 0.4;
                clip(edge - along);
                half opening = (half)(exp(-(edge - along) * 16.0) * saturate((1.45 - _Open * 1.55) * 6.0));

                half rib = Stroke(input.uv0.z, _Rib * (1.25 - 0.75 * along));
                half rim = Stroke(input.uv0.w, _Rim);
                float side = along * 6.0 - abs(input.uv0.x) * 1.7;
                half vein = Stroke(abs(frac(side) - 0.5), 0.035) * 0.3h * (half)saturate(input.uv0.w * 9.0);
                half inner = (half)exp(-input.uv0.w * 9.0);
                // Some seams open wide, some are only a hair.
                float seam = min(min(input.uv1.x, input.uv1.y), 1.0 - input.uv1.x - input.uv1.y);
                half crack = Stroke(seam, 0.008 + 0.05 * input.uv1.z * input.uv1.z) * input.light.z * (half)smoothstep(0.04, 0.3, along);
                half flying = _Burst >= 0.0 ? 1.0h : 0.0h;

                half lines = saturate(rib + rim + vein) * _Glow;
                half wave = input.light.x;
                half leaf = _Opacity * (0.55h + 0.45h * (half)along) + inner * 0.22h + wave * 0.18h + flying * (0.16h + 0.3h * (half)input.uv1.z);
                half3 colour = _Leaf.rgb * leaf + _Line.rgb * (lines * (0.75h + wave) + opening * 0.7h + inner * 0.1h + wave * 0.22h);
                colour = lerp(colour, half3(0.86h, 1.0h, 0.72h), crack * 0.85h);
                half cover = saturate(leaf + lines * 0.75h + opening * 0.5h + crack * 0.8h);
                return half4(min(colour, 1.0h), cover) * input.light.y;
            }
            ENDHLSL
        }
    }
}
