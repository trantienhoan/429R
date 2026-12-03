// The game's panoramic night sky (as Unity's Skybox/Panoramic: one 360 picture, latitude-longitude) with a soft band of
// coloured light along the horizon, a colour of its own towards each of north (+Z), east (+X), south (-Z) and west (-X),
// blending in between (user 2026-12-01: "I want something like gradient light at the end of skyline, each SWNE has
// different light color"). Tools > 429 Game > Lighting > Skyline Glow On puts it on Halloween_Skybox_Mat (Off: back to
// Skybox/Panoramic); the sky's own settings (_MainTex, _Tint, _Exposure, _Rotation) carry over by name.
// 2026-12-03 (user: "do the soft skyline for all sky used in the game" + "we are almost a horror game, the sky light are
// too lovely, make it scarier, colder"): a horizon haze (under the horizon the sky is the fog's own colour, thinning out
// going up, so far ground that fades into the fog, or the opening's dark ground, meets the sky with no line) and cold,
// dim glow colours.
Shader "429/Skybox/Panoramic Horizon Glow"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (.5, .5, .5, .5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _MainTex ("Spherical  (HDR)", 2D) = "grey" {}
        [Header(Horizon glow)]
        [HDR] _GlowNorth ("North (+Z)", Color) = (0.16, 0.3, 0.5, 1)
        [HDR] _GlowEast ("East (+X)", Color) = (0.3, 0.46, 0.5, 1)
        [HDR] _GlowSouth ("South (-Z)", Color) = (0.32, 0.05, 0.09, 1)
        [HDR] _GlowWest ("West (-X)", Color) = (0.12, 0.32, 0.26, 1)
        _GlowStrength ("Strength", Range(0, 4)) = 0.6
        _GlowUp ("Reach above the horizon", Range(0.01, 1)) = 0.12
        _GlowDown ("Reach below the horizon", Range(0.002, 1)) = 0.06   // user 2026-12-03: 0.06 (was 0.03), a soft edge under the horizon
        _GlowHorizon ("Horizon height", Range(-0.5, 0.5)) = 0
        _GlowBlend ("Colour blend (higher = sharper)", Range(0.5, 8)) = 1.5
        [Header(Horizon haze (the fog colour))]
        _HazeUp ("Haze reach above the horizon", Range(0.001, 0.5)) = 0.08
        _HazeStrength ("Haze strength (0 = off)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _MainTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            half4 _GlowNorth, _GlowEast, _GlowSouth, _GlowWest;
            half _GlowStrength, _GlowUp, _GlowDown, _GlowHorizon, _GlowBlend;
            half _HazeUp, _HazeStrength;

            inline float2 ToRadialCoords(float3 coords)
            {
                float3 n = normalize(coords);
                float latitude = acos(n.y);
                float longitude = atan2(n.z, n.x);
                float2 sphereCoords = float2(longitude, latitude) * float2(0.5 / UNITY_PI, 1.0 / UNITY_PI);
                return float2(0.5, 1.0) - sphereCoords;
            }

            float3 RotateAroundYInDegrees(float3 vertex, float degrees)
            {
                float alpha = degrees * UNITY_PI / 180.0;
                float sina, cosa;
                sincos(alpha, sina, cosa);
                float2x2 m = float2x2(cosa, -sina, sina, cosa);
                return float3(mul(m, vertex.xz), vertex.y).xzy;
            }

            struct appdata_t
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 texcoord : TEXCOORD0;
                float3 dir : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 rotated = RotateAroundYInDegrees(v.vertex.xyz, _Rotation);
                o.vertex = UnityObjectToClipPos(rotated);
                o.texcoord = v.vertex.xyz;   // the picture turns with _Rotation ...
                o.dir = rotated;             // ... the glow stays on the world's compass
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half4 tex = tex2D(_MainTex, ToRadialCoords(i.texcoord));
                half3 c = DecodeHDR(tex, _MainTex_HDR);
                c = c * _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure;

                float3 d = normalize(i.dir);
                float h = d.y - _GlowHorizon;
                float band = h >= 0.0 ? exp(-h / _GlowUp) : exp(h / _GlowDown);
                float2 flat = normalize(d.xz + float2(1e-5, 1e-5));
                float n = pow(saturate(flat.y), _GlowBlend);
                float s = pow(saturate(-flat.y), _GlowBlend);
                float e = pow(saturate(flat.x), _GlowBlend);
                float w = pow(saturate(-flat.x), _GlowBlend);
                half3 glow = (_GlowNorth.rgb * n + _GlowEast.rgb * e + _GlowSouth.rgb * s + _GlowWest.rgb * w) / max(n + e + s + w, 1e-4);
                c += glow * (band * _GlowStrength);

                // Under the horizon the sky is the fog's colour (what far ground fades into; the opening's dark ground is
                // the same colour), thinning out over _HazeUp above it: no line where the ground's far edge meets the sky.
                float haze = (1.0 - smoothstep(0.0, _HazeUp, d.y)) * _HazeStrength;
                c = lerp(c, unity_FogColor.rgb, haze);
                return half4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
