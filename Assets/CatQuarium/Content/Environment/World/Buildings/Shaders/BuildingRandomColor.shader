// URP's lit shader, with each building given its own colour. The colour is worked out from where the building's pivot
// stands in the world, so it is the same every game and across every client, and it never changes while the game runs.
// Buildings must not be statically batched: batching throws away each building's own pivot.
Shader "CatQuarium/Building Random Color"
{
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour when not random", Color) = (1, 1, 1, 1)
        [Enum(Plain,0,Paint,1,Wood,2,Aquarium,3,WoodUV,4,Window,5)] _Finish ("Surface finish", Float) = 0
        [HDR] _WindowGlow ("Window glow", Color) = (1.4, 0.78, 0.32, 1)
        _LitFraction ("Fraction lit at night", Range(0, 1)) = 0.42
        _Paint ("Paint (tiling per metre)", 2D) = "gray" {}
        _Grain ("Wood grain", 2D) = "gray" {}
        _PaintStrength ("Paint variation", Range(0, 5)) = 3
        _GrainStrength ("Wood variation", Range(0, 8)) = 5
        _GrainLightness ("Wood lightness", Range(0.5, 1.5)) = 1
        _RandomAmount ("Random colour amount", Range(0, 1)) = 1
        _Seed ("Seed (change to re-roll every building)", Float) = 0
        _CellSize ("Position step (metres)", Float) = 2
        [IntRange] _ColorCount ("Colours in use", Range(1, 8)) = 8
        _Color0 ("Colour 1", Color) = (0.561, 0.722, 0.816, 1)
        _Color1 ("Colour 2", Color) = (0.616, 0.733, 0.604, 1)
        _Color2 ("Colour 3", Color) = (0.949, 0.851, 0.549, 1)
        _Color3 ("Colour 4", Color) = (0.910, 0.627, 0.541, 1)
        _Color4 ("Colour 5", Color) = (0.710, 0.651, 0.831, 1)
        _Color5 ("Colour 6", Color) = (0.941, 0.902, 0.824, 1)
        _Color6 ("Colour 7", Color) = (0.957, 0.769, 0.627, 1)
        _Color7 ("Colour 8", Color) = (0.498, 0.749, 0.710, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
        _Metallic ("Metallic", Range(0, 1)) = 0
        [Normal] _BumpMap ("Normal map", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "DisableBatching" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #define _NORMALMAP 1

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _VOLUMETRIC_FOG
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

            TEXTURE2D(_Paint);
            SAMPLER(sampler_Paint);
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            float4 _Paint_ST, _Grain_ST;
            float _Finish, _PaintStrength, _GrainStrength, _GrainLightness;
            float _CatQuariumNightWindows, _LitFraction;
            float4 _WindowGlow;
            float _RandomAmount, _Seed, _CellSize, _ColorCount;
            float4 _Color0, _Color1, _Color2, _Color3, _Color4, _Color5, _Color6, _Color7;

            // PCG hash: the same answer on every device.
            uint Pcg(uint v)
            {
                uint state = v * 747796405u + 2891336453u;
                uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
                return (word >> 22u) ^ word;
            }

            uint BuildingHash()
            {
                float3 pivot = GetObjectToWorldMatrix()._m03_m13_m23;
                int3 cell = (int3)floor(pivot / max(_CellSize, 0.01));
                return Pcg((uint)cell.x + Pcg((uint)cell.y + Pcg((uint)cell.z + Pcg((uint)(int)_Seed))));
            }

            float3 RandomBuildingColour()
            {
                uint i = Pcg(BuildingHash()) % (uint)clamp(round(_ColorCount), 1.0, 8.0);
                float3 palette[8] = { _Color0.rgb, _Color1.rgb, _Color2.rgb, _Color3.rgb, _Color4.rgb, _Color5.rgb, _Color6.rgb, _Color7.rgb };
                return palette[i];
            }

            // Some shops have no UVs. Project onto the dominant plane so grain runs along each sign.
            float2 FacadeUV(float3 positionWS, float3 normalWS)
            {
                float3 n = abs(normalWS);
                if (n.y > max(n.x, n.z)) return positionWS.xz;
                return n.x > n.z ? positionWS.zy : positionWS.xy;
            }

            // The aquarium uses one material and an 8 by 8 palette. Leave the glass, fish, brass and fabric alone.
            float2 AquariumFinish(float2 uv)
            {
                float cell = dot(floor(uv * 8), float2(1, 8));
                if (cell == 0) return float2(1, 0);                         // Painted masonry
                if (cell == 20 || cell == 22) return float2(0, 1);         // Walnut signs
                if (cell == 21 || cell == 42 || cell == 43) return float2(0, 0.7); // Shutters and joinery
                if (cell == 8 || cell == 9) return float2(0, 0.08);        // Cream trim
                return 0;
            }

            void InitializeBuildingSurfaceData(float2 uv, float3 positionWS, float3 normalWS, out SurfaceData surface)
            {
                InitializeStandardLitSurfaceData(uv, surface);
                if (_Finish == 5)
                {
                    // WindowImporter stores one ID across the whole pane and its height from sill to lintel.
                    if (_CatQuariumNightWindows > 0 && uv.x >= 0.5)
                    {
                        uint h = Pcg(BuildingHash() + (uint)round(uv.x));
                        if ((float)(h & 65535u) < _LitFraction * 65536.0)
                        {
                            float warmth = (float)(h >> 16u) / 65535.0;
                            float3 tint = lerp(float3(1, 0.76, 0.54), float3(1, 1.09, 1.3), warmth);
                            surface.emission = _WindowGlow.rgb * tint * lerp(0.64, 1.12, saturate(uv.y));
                        }
                    }
                    return;
                }
                if (_RandomAmount > 0)
                {
                    float3 tint = lerp(_BaseColor.rgb, RandomBuildingColour(), _RandomAmount);
                    surface.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * tint;
                }
                if (_Finish == 0) return;

                float2 weight = _Finish == 3 ? AquariumFinish(uv) : float2(_Finish == 1, _Finish != 1);
                // The open/closed board turns. Keep its grain attached to the mesh.
                float2 coords = _Finish == 4 ? uv : FacadeUV(positionWS, normalWS);
                // Centre the two linear red-channel maps on their means to preserve the building colours.
                if (weight.x > 0)
                {
                    half paint = SAMPLE_TEXTURE2D(_Paint, sampler_Paint, TRANSFORM_TEX(coords, _Paint)).r;
                    surface.albedo *= max(0, 1 + (paint - 0.706) * _PaintStrength * weight.x);
                }
                if (weight.y > 0)
                {
                    half grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, TRANSFORM_TEX(coords, _Grain)).r;
                    float variation = max(0.1, 1 + (grain - 0.448) * _GrainStrength * weight.y);
                    // Approximate a perceptual brightness adjustment in linear light.
                    float gain = lerp(1, _GrainLightness, weight.y * weight.y);
                    surface.albedo *= variation * gain * gain;
                }
            }

            #define InitializeStandardLitSurfaceData(uv, data) \
                InitializeBuildingSurfaceData(uv, input.positionWS, input.normalWS, data)
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #define _NORMALMAP 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
