// The glass-break death (Death Glass, the back road runner's death, user 2026-12-09): the frozen picture of the view on
// a pane in front of the head, its pieces and the crack lines. Drawn over everything (ZTest Always), both sides. The
// colour is the picture (white without one) times the vertex colour and _Color; the alpha is only the vertex colour's
// and _Color's, never the picture's (a camera's picture can have any alpha).
Shader "429/Death Glass"
{
    Properties
    {
        _MainTex("Picture", 2D) = "white" {}
        [HDR] _Color("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Overlay+10" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        LOD 100

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Always
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 c = tex2D(_MainTex, i.uv).rgb * i.color.rgb * _Color.rgb;
                return float4(c, saturate(i.color.a * _Color.a));
            }
            ENDCG
        }
    }
}
