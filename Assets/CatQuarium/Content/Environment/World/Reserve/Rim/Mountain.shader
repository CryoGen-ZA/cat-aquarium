// World-space projection keeps rock scale consistent on steep faces and across mesh sections.
Shader "CatQuarium/Mountain"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Cliff", 2D) = "white" {}
        [NoScaleOffset][Normal] _CliffNormal ("Cliff normal", 2D) = "bump" {}
        [NoScaleOffset] _Meadow ("Meadow", 2D) = "white" {}
        [NoScaleOffset] _Weathering ("Weathering (G)", 2D) = "gray" {}
        _BaseColor ("Stone tint", Color) = (0.88, 0.87, 0.85, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.09
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _ZWrite ("Z Write", Float) = 1
        [HideInInspector] _AlphaToMask ("Alpha To Mask", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Mountain"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment MountainFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            TEXTURE2D(_CliffNormal); SAMPLER(sampler_CliffNormal);
            TEXTURE2D(_Meadow); SAMPLER(sampler_Meadow);
            TEXTURE2D(_Weathering); SAMPLER(sampler_Weathering);

            half Weather(float2 p)
            {
                return SAMPLE_TEXTURE2D(_Weathering, sampler_Weathering, p).g - 0.5h;
            }

            half2 Bump(float2 p)
            {
                return UnpackNormal(SAMPLE_TEXTURE2D(_CliffNormal, sampler_CliffNormal, p)).xy;
            }

            half4 MountainFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                InputData light;
                InitializeInputData(input, half3(0,0,1), light);
                float3 p = GetAbsolutePositionWS(light.positionWS);
                half3 n = normalize(light.normalWS);
                half3 w = n*n;
                w *= w;
                w /= dot(w, half3(1,1,1));

                // Irregular strata, with finer weathering along the margins of snow and turf.
                float2 plane = float2(p.x + 0.57*p.z, p.y - 0.38*p.z + 0.17*p.x);
                half broad = Weather(plane / 96.0);
                half folds = Weather(float2(p.z - p.x, p.y * 2.6 + p.x * 0.31) / 41.0);
                half grain = Weather(plane / 9.0);
                half gullies = Weather(float2(p.x - p.z + 8*broad, p.y*0.42 + 0.2*p.z) / 45.0);
                half variation = broad + 0.59h*folds + 0.41h*grain + 0.54h*gullies;
                float3 uv = p * float3(0.041,0.069,0.041);
                uv.xz += float2(broad, gullies)*0.23;
                uv.y += 0.32*broad + 0.044*folds + 0.07*gullies;
                half3 rock = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv.zy).rgb * w.x
                           + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv.xz).rgb * w.y
                           + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv.xy).rgb * w.z;
                half3 crag = half3(0,0,0);
                crag.zy += Bump(uv.zy)*w.x;
                crag.xz += Bump(uv.xz)*w.y;
                crag.xy += Bump(uv.xy)*w.z;
                half height = p.y + 54.0h * variation;
                half canopy = saturate(input.uv.x);
                half shelter = saturate(input.uv.y);
                half shelf = n.y + 0.51h*variation + 0.19h*grain + 0.075h*canopy;
                half turf = smoothstep(0.46h, 0.77h, shelf) * (1.0h - smoothstep(64.0h, 122.0h, height))
                          * smoothstep(12.5h, 21.0h, p.y);
                half snow = smoothstep(135.0h, 163.0h, height + (shelf - 0.57h) * 84.0h);
                half3 grass = SAMPLE_TEXTURE2D(_Meadow, sampler_Meadow, p.xz/13.0).rgb;
                half high = smoothstep(28.0h,148.0h,height);
                half3 base = lerp(half3(0.216,0.203,0.177),half3(0.227,0.292,0.375),high);
                half relief = lerp(1.0h, rock.g * 5.6h, 0.43h);
                relief *= 1.0h + 0.63h * gullies + 0.36h * folds;
                half3 stone = base * _BaseColor.rgb * relief * (1.0h + 0.47h * variation);
                half3 moss = lerp(grass * half3(0.88,0.73,0.94), half3(0.094,0.188,0.054), 0.36h);
                half3 snowfield = half3(0.57,0.67,0.75) * (1 + 0.12h*folds + 0.20h*variation);
                half detail = (1.0h - 0.78h*turf) * (1.0h - 0.87h*snow);
                light.normalWS = normalize(n + 0.49h*detail*crag);
                InitializeBakedGIData(input, light);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(lerp(stone,moss,turf),snowfield,snow);
                surface.albedo *= (1.0h - 0.53h*canopy) * (1.0h - 0.34h*shelter);
                surface.normalTS = half3(0,0,1);
                surface.occlusion = 1 - 0.31h*canopy - 0.14h*shelter;
                surface.smoothness = _Smoothness;
                surface.alpha = 1;
                URP_LIGHT_ACCUM4 lit = UniversalFragmentPBR(light, surface, false, false, false, false, true, false, false);
                return half4(ClampExposed(light.preExposureMultiplier * BlendDistanceFog(lit.rgb, input.positionCS)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
    }
}
