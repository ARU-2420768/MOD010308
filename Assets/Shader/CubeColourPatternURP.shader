Shader "Custom/CubeColourPatternURP"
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
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : NORMAL;
                float2 uv          : TEXCOORD0;
            };

            TEXTURE2D(_PatternTex);
            SAMPLER(sampler_PatternTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _PatternTex_ST;
                float4 _PatternTint;
                float  _Highlight;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _PatternTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half mask = saturate(SAMPLE_TEXTURE2D(_PatternTex, sampler_PatternTex, IN.uv).r);
                half3 albedo = lerp(_BaseColor.rgb, _PatternTint.rgb, mask);

                Light mainLight = GetMainLight();
                half3 normalWS = normalize(IN.normalWS);
                half ndotl = max(0.35h, saturate(dot(normalWS, normalize(mainLight.direction))));
                half3 lit = albedo * (mainLight.color.rgb * ndotl + SampleSH(normalWS));
                lit += lit * _Highlight;

                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
    }
}