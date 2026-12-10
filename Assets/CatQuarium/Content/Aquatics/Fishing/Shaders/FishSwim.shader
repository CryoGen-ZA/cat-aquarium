// URP's lit shader, cut out along the picture's transparency, with the tail swaying from side to side. The mesh is one
// unit long along X with its nose towards +X.
Shader "CatQuarium/Fish Swim"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Cutoff ("Cut out below", Range(0, 1)) = 0.5
        _Roughness ("Roughness", Range(0, 1)) = 0.7
        [NoScaleOffset] _RoughnessMap ("Roughness map (white is rough)", 2D) = "white" {}
        _SpecColor ("Specular colour", Color) = (0.2, 0.2, 0.2, 1)
        [NoScaleOffset] _SpecGlossMap ("Specular map", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #define _ALPHATEST_ON 1
        // Shine is given as a colour of its own, rather than worked out from how metallic a thing is.
        #define _SPECULAR_SETUP 1
        // Set for each swimming fish, and run forward to make its tail beat faster while it sprints.
        float _SwimPhase;
        // Nothing at the nose, most at the tail. The height of each fish keeps them out of step.
        #define SWIM(p) p.z += sin(_Time.y * 3.0 + _SwimPhase + p.x * 6.0 + GetObjectToWorldMatrix()._m13 * 40.0) \
            * 0.08 * saturate(0.5 - p.x) * saturate(0.5 - p.x)
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex SwimVertex
            #pragma fragment LitPassFragment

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

            TEXTURE2D(_RoughnessMap);
            float _Roughness;

            // The lit shader's surface, with roughness and shine taken from this shader's own settings.
            void InitializeFishSurfaceData(float2 uv, out SurfaceData surface)
            {
                InitializeStandardLitSurfaceData(uv, surface);
                surface.specular = _SpecColor.rgb * SAMPLE_TEXTURE2D(_SpecGlossMap, sampler_BaseMap, uv).rgb;
                surface.smoothness = 1.0 - saturate(_Roughness * SAMPLE_TEXTURE2D(_RoughnessMap, sampler_BaseMap, uv).r);
            }

            #define InitializeStandardLitSurfaceData InitializeFishSurfaceData
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            Varyings SwimVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SWIM(input.positionOS);
                return LitPassVertex(input);
            }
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
            #pragma vertex SwimVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"

            Varyings SwimVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SWIM(input.position);
                return DepthOnlyVertex(input);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex SwimVertex
            #pragma fragment DepthNormalsFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"

            Varyings SwimVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SWIM(input.positionOS);
                return DepthNormalsVertex(input);
            }
            ENDHLSL
        }
    }
}
