Shader "Custom/SoapOverlay"
{
    Properties
    {
        _MaskTex ("Erase Mask (RT)", 2D) = "white" {}
        _Color ("Soap Color", Color) = (0.85, 0.95, 1.0, 0.95)
        _EdgeSoftness ("Edge Softness", Range(0.001, 0.1)) = 0.02
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MaskTex;
            fixed4 _Color;
            float _EdgeSoftness;

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target {
                float dist = distance(i.uv, float2(0.5, 0.5));
                float circle = 1.0 - smoothstep(0.5 - _EdgeSoftness, 0.5, dist);
                float mask = tex2D(_MaskTex, i.uv).r;

                fixed4 col = _Color;
                col.a *= circle * mask;
                return col;
            }
            ENDCG
        }
    }
}