Shader "Custom/CubeColourPattern"
{
    Properties
    {
        _BaseColor ("Base Colour", Color) = (1, 1, 1, 1)
        _PatternTex ("Pattern Mask (B&W)", 2D) = "white" {}
        _PatternTint ("Pattern Colour", Color) = (1, 1, 1, 1)
        _Highlight ("Highlight Boost", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos    : SV_POSITION;
                float3 normal : NORMAL;
                float2 uv     : TEXCOORD0;
            };

            fixed4 _BaseColor;
            sampler2D _PatternTex;
            float4 _PatternTex_ST;
            fixed4 _PatternTint;
            float _Highlight;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = TRANSFORM_TEX(v.uv, _PatternTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Read brightness from the B&W pattern texture (0 = black, 1 = white)
                float mask = saturate(tex2D(_PatternTex, i.uv).r);

                // Blend between the cube's base colour and the pattern colour
                fixed3 col = lerp(_BaseColor.rgb, _PatternTint.rgb, mask);

                // Simple light shading so faces remain easy to read
                fixed3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndotl = max(0.35, dot(normalize(i.normal), lightDir));
                col *= ndotl;

                // Optional highlight lift when dragged or selected
                col += col * _Highlight;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}