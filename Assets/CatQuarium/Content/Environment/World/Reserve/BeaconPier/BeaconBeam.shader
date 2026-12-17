Shader "CatQuarium/Beacon Beam"
{
    Properties
    {
        [HDR] _BeamColor ("Light", Color) = (1, 0.84, 0.48, 0.36)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ColorMask RGB
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BeamColor;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float distanceAlong : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normal);
                o.distanceAlong = uv.x;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Thin out towards the silhouette of the cone and let the beam dissolve over the sea.
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half facing = saturate(dot(view, normalize(i.normalWS)));
                half reach = saturate(1 - i.distanceAlong);
                half density = facing * facing * reach * reach;
                return half4(_BeamColor.rgb, _BeamColor.a * density);
            }
            ENDHLSL
        }
    }
}
