// The pool shader measures depth vertically, so free-falling water uses the river palette
// and foam in the streams' own coordinates. UV.y increases with flight time down each arc.
Shader "CatQuarium/Fountain Cascade"
{
    Properties
    {
        _ShallowColor ("Shallow colour", Color) = (0.31, 0.76, 0.69, 1)
        _DeepColor ("Deep colour", Color) = (0.1, 0.46, 0.52, 1)
        _FoamColor ("Foam colour", Color) = (0.95, 0.98, 1, 1)
        [NoScaleOffset] _FoamTex ("Foam (R cells, G soft noise)", 2D) = "white" {}
        _Speed ("Flow speed", Range(0, 3)) = 1.6
        _LightFloor ("Minimum light (night)", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_FoamTex);
            SAMPLER(sampler_FoamTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _Speed;
                float _LightFloor;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = uv;
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = SampleSH(half3(0, 1, 0)) + sun.color * sun.shadowAttenuation
                            * saturate(sun.direction.y) * 0.65;
                light = clamp(light, _LightFloor, 1.25);
                float time = _Time.y * _Speed;
                half3 colour;
                half alpha;
                if (i.uv.x > 2.5)
                {
                    // Splash discs are centred at (4,2). Break up each expanding ring with foam cells.
                    float2 p = i.uv - float2(4, 2);
                    float2 cells = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, p * 0.24 + time * 0.13).rg;
                    float r = length(p) + (cells.g - 0.5) * 0.15;
                    float wave = frac(2.2 * r - time + dot(i.positionWS.xz, float2(0.31, 0.18)));
                    float ring = 1.0 - smoothstep(0.025, 0.115, abs(wave - 0.5));
                    float froth = 1.0 - smoothstep(0.18, 0.54, r - cells.r * 0.22);
                    alpha = saturate(froth + ring * 0.8) * (1.0 - smoothstep(0.51, 0.96, r));
                    colour = _FoamColor.rgb;
                }
                else
                {
                    float2 scroll = float2(i.uv.x, (i.uv.y - time) * 0.48);
                    float2 cells = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, scroll).rg;
                    half edge = 1.0 - saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS)));
                    half streak = smoothstep(0.54, 0.76, cells.g + cells.r * 0.23);
                    half foam = saturate(streak * 0.78 + edge * edge + smoothstep(0.84, 1.02, i.uv.y) * 0.65);
                    colour = lerp(_DeepColor.rgb, _ShallowColor.rgb, 0.52 + cells.g * 0.47);
                    colour = lerp(colour, _FoamColor.rgb, foam);
                    alpha = 0.79 + foam * 0.21;
                }
                return half4(MixFog(colour * light, i.fog), alpha);
            }
            ENDHLSL
        }
    }
}
