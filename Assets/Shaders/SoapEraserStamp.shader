Shader "Custom/SoapEraserStamp"
{
    Properties
    {
        _MainTex ("Brush Texture", 2D) = "white" {}
        _Strength ("Erase Strength", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZTest Always Cull Off ZWrite Off

        BlendOp RevSub
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Strength;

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
                float brushAlpha = tex2D(_MainTex, i.uv).a;
                return fixed4(1, 1, 1, brushAlpha * _Strength);
            }
            ENDCG
        }
    }
}