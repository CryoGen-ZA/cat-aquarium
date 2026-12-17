// Sky for the nature reserve (URP): single-scattering atmosphere, a raymarched cloud layer and a sun disc.
//
//  * Atmosphere: Rayleigh + Mie scattering along each view ray, with the light's own path through the air, so the sky
//    reddens as the sun sinks and the dusk glow lasts until the sun is well below the horizon.
//  * Clouds: one slab of 3D noise (CloudShape / CloudDetail) marched per pixel, lit by the sun, or the moon at night.
//    _CQ_CLOUDS_STYLIZED swaps the soft shading for chunky, banded clouds. Both share the march.
//  * Below the horizon the sky blends to _CQ_HazeColour, the colour RenderSettings fog is set to, so the far sea
//    meets the sky without a seam.
// The per-frame values (_CQ_*) are written by SkyRenderer; the rest are tuned in the Sky config.
Shader "CatQuarium/Sky"
{
    Properties
    {
        [Header(Driven by SkyRenderer)]
        [HideInInspector] _CQ_SunDir ("Direction to the sun", Vector) = (0.5, 0.6, 0.6, 0)
        [HideInInspector] _CQ_MoonDir ("Direction to the moon", Vector) = (-0.5, 0.5, -0.7, 0)
        [HideInInspector] _CQ_MoonColour ("Moonlight", Color) = (0.05, 0.07, 0.12, 1)
        [HideInInspector] _CQ_HazeColour ("Horizon haze (linear)", Vector) = (0.62, 0.72, 0.85, 1)
        [HideInInspector] _CQ_Ambient ("Sky light on the clouds (linear)", Vector) = (0.3, 0.4, 0.6, 1)
        [HideInInspector] _CQ_ShapeScroll ("Shape noise drift", Vector) = (0, 0, 0, 0)
        [HideInInspector] _CQ_DetailScroll ("Detail noise drift", Vector) = (0, 0, 0, 0)
        [HideInInspector] _CQ_Twilight ("Twilight", Range(0, 1)) = 0

        [Header(Atmosphere)]
        _RayleighScale ("Rayleigh scattering", Range(0, 4)) = 1
        _MieScale ("Mie scattering", Range(0, 4)) = 1
        _OzoneScale ("Ozone absorption", Range(0, 4)) = 1
        _MieG ("Mie anisotropy", Range(0, 0.99)) = 0.76
        _SunPower ("Sun power", Float) = 22
        _SunExtinction ("Sun reddening", Range(0, 2)) = 0.7
        _TwilightGlow ("Afterglow", Range(0, 4)) = 1
        _AtmosphereSteps ("View steps", Range(2, 16)) = 8
        _AtmosphereLightSteps ("Light steps", Range(1, 8)) = 4
        _NightColour ("Night sky", Color) = (0.012, 0.02, 0.045, 1)

        [Header(Sun)]
        _SunDiscSize ("Sun disc radius (radians)", Float) = 0.014
        _SunDiscPower ("Sun disc brightness", Float) = 40

        [Header(Clouds)]
        [NoScaleOffset] _CloudShape ("Shape noise (3D)", 3D) = "" {}
        [NoScaleOffset] _CloudDetail ("Detail noise (3D)", 3D) = "" {}
        _CloudBase ("Base altitude (m)", Float) = 1800
        _CloudTop ("Top altitude (m)", Float) = 3000
        _CloudCoverage ("Coverage", Range(0, 1)) = 0.5
        _CloudDensity ("Density (1/m)", Float) = 0.004
        _CloudShapeTile ("Shape size (m)", Float) = 12000
        _CloudDetailTile ("Detail size (m)", Float) = 2500
        _CloudDetailAmount ("Detail erosion", Range(0, 1)) = 0.35
        _CloudRange ("Furthest distance (m)", Float) = 60000
        _CloudMaxStep ("Longest step (m)", Float) = 450
        _CloudSteps ("View steps", Range(4, 64)) = 24
        _CloudLightSteps ("Light steps", Range(1, 6)) = 3
        _CloudLightStrength ("Sunlight strength", Float) = 3
        _CloudAmbient ("Sky light strength", Float) = 1
        _CloudSilver ("Silver lining", Range(0, 2)) = 1
        _CloudPowder ("Dark edges", Range(0, 1)) = 0.3

        [Header(Stylized clouds)]
        _StylizedSoftness ("Edge softness", Range(0.005, 0.3)) = 0.06
        _StylizedDensity ("Density (1/m)", Float) = 0.012
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Background"
            "Queue" = "Background"
            "RenderPipeline" = "UniversalPipeline"
            "PreviewType" = "Skybox"
        }

        Pass
        {
            Name "Sky"
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _CQ_CLOUDS_STYLIZED

            #include "CatQuariumSky.hlsl"
            ENDHLSL
        }
    }

    Fallback Off
}
