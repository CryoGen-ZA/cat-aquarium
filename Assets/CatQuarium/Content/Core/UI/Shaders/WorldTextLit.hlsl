#ifndef CATQUARIUM_WORLD_TEXT_LIT_INCLUDED
#define CATQUARIUM_WORLD_TEXT_LIT_INCLUDED

// Lighting for UI Toolkit text and panels in the world. Called from a custom function node in WorldTextLit.shadergraph.
// Lambert from the main light (with shadows), the additional lights and the ambient probe, tinted onto the element colour.

#ifndef SHADERGRAPH_PREVIEW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#endif

void LitWorldText_float(float3 positionWS, float3 color, float minLight, out float3 result)
{
#ifdef SHADERGRAPH_PREVIEW
    result = color;
#else
    // The panel is flat, so its normal is the cross product of the position derivatives, turned to face the camera.
    float3 normalWS = normalize(cross(ddy(positionWS), ddx(positionWS)));
    float3 toCamera = _WorldSpaceCameraPos - positionWS;
    normalWS = dot(normalWS, toCamera) < 0.0 ? -normalWS : normalWS;

    // A little along the normal keeps the text out of the shadow of the board it hangs on.
    float3 shadowPos = positionWS + normalWS * 0.02;

    half3 light = SampleSH(normalWS);

    Light mainLight = GetMainLight(TransformWorldToShadowCoord(shadowPos), shadowPos, half4(1, 1, 1, 1));
    light += mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation * saturate(dot(normalWS, mainLight.direction)));

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    // Forward+ finds the lights for this pixel from its screen position (0..1, origin as SV_Position's).
    float4 clip = TransformWorldToHClip(positionWS);
    float2 screenUV = clip.xy / clip.w * 0.5 + 0.5;
#if UNITY_UV_STARTS_AT_TOP
    screenUV.y = 1.0 - screenUV.y;
#endif
    inputData.normalizedScreenSpaceUV = screenUV;

    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light extra = GetAdditionalLight(lightIndex, shadowPos, half4(1, 1, 1, 1));
        light += extra.color * (extra.distanceAttenuation * extra.shadowAttenuation * saturate(dot(normalWS, extra.direction)));
    LIGHT_LOOP_END
#endif

    result = color * max(light, minLight.xxx);
#endif
}

#endif
