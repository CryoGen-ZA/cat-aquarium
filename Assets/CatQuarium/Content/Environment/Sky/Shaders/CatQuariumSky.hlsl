#ifndef CATQUARIUM_SKY_INCLUDED
#define CATQUARIUM_SKY_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE3D(_CloudShape);
SAMPLER(sampler_CloudShape);
TEXTURE3D(_CloudDetail);
SAMPLER(sampler_CloudDetail);

// Shared by the menu sky and the runtime sky material, including reflection captures.
float _CQ_CloudsDisabled;

CBUFFER_START(UnityPerMaterial)
    float4 _CQ_SunDir;
    float4 _CQ_MoonDir;
    float4 _CQ_MoonColour;
    float4 _CQ_HazeColour;
    float4 _CQ_Ambient;
    float4 _CQ_ShapeScroll;
    float4 _CQ_DetailScroll;
    float4 _NightColour;
    float _CQ_Twilight;
    float _TwilightGlow;
    float _RayleighScale;
    float _MieScale;
    float _OzoneScale;
    float _MieG;
    float _SunPower;
    float _SunExtinction;
    float _AtmosphereSteps;
    float _AtmosphereLightSteps;
    float _SunDiscSize;
    float _SunDiscPower;
    float _CloudBase;
    float _CloudTop;
    float _CloudCoverage;
    float _CloudDensity;
    float _CloudShapeTile;
    float _CloudDetailTile;
    float _CloudDetailAmount;
    float _CloudRange;
    float _CloudMaxStep;
    float _CloudSteps;
    float _CloudLightSteps;
    float _CloudLightStrength;
    float _CloudAmbient;
    float _CloudSilver;
    float _CloudPowder;
    float _StylizedSoftness;
    float _StylizedDensity;
CBUFFER_END

// ---------------------------------------------------------------------------------------------------------------------
// Atmosphere. Earth-sized planet, metres. The observer sits a little above the ground.
// ---------------------------------------------------------------------------------------------------------------------

static const float PlanetRadius = 6360000.0;
static const float AtmosphereRadius = 6420000.0;
static const float3 RayleighBeta = float3(5.8e-6, 13.5e-6, 33.1e-6);
static const float MieBeta = 21e-6;
// Ozone absorbs red and green, which keeps the zenith blue as the sun sets.
static const float3 OzoneBeta = float3(0.65e-6, 1.881e-6, 0.085e-6);
static const float RayleighHeight = 8000.0;
static const float MieHeight = 1200.0;
static const float ObserverHeight = 50.0;
// Light that travels through the ground is not a real case; this stops the density from running away.
static const float LowestHeight = -30000.0;

float2 RaySphere(float3 origin, float3 dir, float radius)
{
    float b = dot(origin, dir);
    float c = dot(origin, origin) - radius * radius;
    float disc = b * b - c;
    if (disc < 0.0)
    {
        return float2(-1.0, -1.0);
    }

    float root = sqrt(disc);
    return float2(-b - root, -b + root);
}

// Rayleigh, Mie and ozone density at a point.
float3 DensityAt(float3 position)
{
    float height = max(length(position) - PlanetRadius, LowestHeight);
    float ozone = saturate(1.0 - abs(height - 25000.0) / 15000.0);
    return float3(exp(-height / RayleighHeight), exp(-height / MieHeight), ozone);
}

// Optical depth from a point to the edge of the atmosphere along a direction. Samples sit close to the start, where
// the air is thick.
float3 OpticalDepth(float3 origin, float3 dir, int steps)
{
    float reach = RaySphere(origin, dir, AtmosphereRadius).y;
    float3 depth = 0.0;
    float previous = 0.0;
    for (int i = 0; i < steps; i++)
    {
        float u = (i + 1.0) / steps;
        float t = reach * u * u;
        float mid = 0.5 * (previous + t);
        depth += DensityAt(origin + dir * mid) * (t - previous);
        previous = t;
    }

    return depth;
}

float3 Transmittance(float3 depth)
{
    return exp(-(RayleighBeta * _RayleighScale * depth.x + MieBeta * 1.1 * _MieScale * depth.y
        + OzoneBeta * _OzoneScale * depth.z));
}

// What is left of the sunlight after it crosses the air to the observer, damped by _SunExtinction.
float3 SunTransmittance(float3 sunDir)
{
    float3 origin = float3(0.0, PlanetRadius + ObserverHeight, 0.0);
    float3 depth = OpticalDepth(origin, sunDir, 12);
    return pow(Transmittance(depth), _SunExtinction);
}

float3 Atmosphere(float3 dir, float3 sunDir)
{
    float3 origin = float3(0.0, PlanetRadius + ObserverHeight, 0.0);
    float reach = RaySphere(origin, dir, AtmosphereRadius).y;
    int viewSteps = (int)_AtmosphereSteps;
    int lightSteps = (int)_AtmosphereLightSteps;

    float cosine = dot(dir, sunDir);
    float rayleighPhase = 0.0596831 * (1.0 + cosine * cosine);
    float g = _MieG;
    float miePhase = 0.1193662 * ((1.0 - g * g) * (1.0 + cosine * cosine))
        / ((2.0 + g * g) * pow(max(1.0 + g * g - 2.0 * g * cosine, 1e-4), 1.5));

    float3 rayleigh = 0.0;
    float3 mie = 0.0;
    float3 viewDepth = 0.0;
    float previous = 0.0;
    for (int i = 0; i < viewSteps; i++)
    {
        float u = (i + 1.0) / viewSteps;
        float t = reach * u * u;
        float mid = 0.5 * (previous + t);
        float dt = t - previous;
        previous = t;

        float3 position = origin + dir * mid;
        float3 density = DensityAt(position) * dt;
        viewDepth += density;

        float3 lightDepth = OpticalDepth(position, sunDir, lightSteps);
        float3 attenuation = Transmittance(viewDepth + lightDepth);
        rayleigh += attenuation * density.x;
        mie += attenuation * density.y;
    }

    return _SunPower * (rayleigh * RayleighBeta * _RayleighScale * rayleighPhase
        + mie * MieBeta * _MieScale * miePhase);
}

// ---------------------------------------------------------------------------------------------------------------------
// Clouds
// ---------------------------------------------------------------------------------------------------------------------

float InterleavedGradientNoise(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

float HenyeyGreenstein(float cosine, float g)
{
    float g2 = g * g;
    return (1.0 - g2) / (4.0 * PI * pow(max(1.0 + g2 - 2.0 * g * cosine, 1e-4), 1.5));
}

// `detailBlur` is how far the march steps outgrow the detail texels, so detail they cannot resolve fades out.
float CloudBody(float3 position, float lod, bool detail, float detailBlur)
{
    float height = saturate((position.y - _CloudBase) / (_CloudTop - _CloudBase));
    // A flat-ish base that thickens quickly, and a rounded top.
    float profile = smoothstep(0.0, 0.14, height) * (1.0 - smoothstep(0.5, 1.0, height));
    if (profile <= 0.0)
    {
        return 0.0;
    }

    float3 uvw = position / _CloudShapeTile + _CQ_ShapeScroll.xyz;
    float4 shape = SAMPLE_TEXTURE3D_LOD(_CloudShape, sampler_CloudShape, uvw, lod);
    float billows = dot(shape.gba, float3(0.625, 0.25, 0.125));
    float noise = lerp(shape.r, billows, 0.4);
    float threshold = lerp(0.78, 0.38, _CloudCoverage);

#if defined(_CQ_CLOUDS_STYLIZED)
    // Chunky: an edge that is hard rather than a slow fade. A little fine noise rounds off the flat facets that the
    // coarse shape texture leaves when it is stretched across the sky.
    if (detail)
    {
        float3 fine = SAMPLE_TEXTURE3D_LOD(_CloudDetail, sampler_CloudDetail,
            position / _CloudDetailTile + _CQ_DetailScroll.xyz, lod).rgb;
        noise += (dot(fine, float3(0.625, 0.25, 0.125)) - 0.5) * 0.3 * (1.0 - saturate(detailBlur / 2.0));
    }

    float body = (noise * profile - (threshold + 0.06)) / (1.0 - threshold);
    return smoothstep(0.0, _StylizedSoftness, body);
#else
    float body = saturate((noise * profile - threshold) / (1.0 - threshold));
    if (detail && body > 0.0)
    {
        float3 fine = SAMPLE_TEXTURE3D_LOD(_CloudDetail, sampler_CloudDetail,
            position / _CloudDetailTile + _CQ_DetailScroll.xyz, lod).rgb;
        float erosion = dot(fine, float3(0.625, 0.25, 0.125)) * _CloudDetailAmount * (1.0 - saturate(detailBlur / 2.0));
        body = saturate((body - erosion) / (1.0 - erosion));
    }

    return body;
#endif
}

float CloudExtinction()
{
#if defined(_CQ_CLOUDS_STYLIZED)
    return _StylizedDensity;
#else
    return _CloudDensity;
#endif
}

// Thickness of cloud between a point and the light, over a few steps that grow with distance.
float LightDepth(float3 position, float3 lightDir, int steps, float stretch)
{
    float depth = 0.0;
    float travelled = 0.0;
    float segment = 60.0 * stretch;
    for (int i = 0; i < steps; i++)
    {
        float3 probe = position + lightDir * (travelled + 0.5 * segment);
        depth += CloudBody(probe, 1.0, false, 0.0) * segment;
        travelled += segment;
        segment *= 2.2;
    }

    return depth * CloudExtinction();
}

struct CloudLight
{
    float3 direction;
    float3 colour;
    float3 ambient;
};

// How much of the sky shows through the clouds, from 0 to 1. The clouds' own light comes back in `scattered`.
float MarchClouds(float3 dir, float2 pixel, CloudLight light, out float3 scattered)
{
    scattered = 0.0;
    float3 camera = _WorldSpaceCameraPos;
    if (dir.y < 0.015)
    {
        return 1.0;
    }

    float enter = max((_CloudBase - camera.y) / dir.y, 0.0);
    float leave = (_CloudTop - camera.y) / dir.y;
    if (leave <= enter || enter > _CloudRange)
    {
        return 1.0;
    }

    int steps = (int)_CloudSteps;
    int lightSteps = (int)_CloudLightSteps;
    float stepLength = min((leave - enter) / steps, _CloudMaxStep);
    float jitter = InterleavedGradientNoise(pixel);
    float pixelSize = 1.2 / _ScreenParams.y;
    float detailBlur = log2(max(stepLength / (_CloudDetailTile / 32.0), 1.0));
    float cosine = dot(dir, light.direction);
    // A low sun shines through a long run of cloud, so its test ray is stretched to reach it.
    float stretch = lerp(4.0, 1.0, saturate(light.direction.y * 2.5));

#if defined(_CQ_CLOUDS_STYLIZED)
    float phase = lerp(1.0, 1.0 + 3.0 * pow(saturate(cosine), 6.0), _CloudSilver);
#else
    float forward = HenyeyGreenstein(cosine, 0.65) * 4.0 * PI;
    float backward = HenyeyGreenstein(cosine, -0.3) * 4.0 * PI;
    float phase = lerp(backward, forward, 0.3 * _CloudSilver + 0.1);
#endif

    float extinction = CloudExtinction();
    float transmittance = 1.0;
    float3 colour = 0.0;
    [loop]
    for (int i = 0; i < steps; i++)
    {
        float t = enter + (i + jitter) * stepLength;
        float3 position = camera + dir * t;
        // Far steps are long, so the noise is read from a coarser mip, or the jitter shows up as hatching.
        float lod = clamp(log2(max(max(t * pixelSize, stepLength) / (_CloudShapeTile / 64.0), 1.0)), 0.0, 4.0);
        float body = CloudBody(position, lod, true, detailBlur);
        if (body <= 0.001)
        {
            continue;
        }

        float optical = body * extinction * stepLength;
        float lightDepth = LightDepth(position, light.direction, lightSteps, stretch);
        float height = saturate((position.y - _CloudBase) / (_CloudTop - _CloudBase));

#if defined(_CQ_CLOUDS_STYLIZED)
        // Flat bands of light over a cool shade, so every cloud reads as a lit side and a shaded side.
        float reach = exp(-lightDepth);
        float bands = 0.25 + 0.35 * smoothstep(0.2, 0.28, reach) + 0.4 * smoothstep(0.55, 0.63, reach);
        float3 shade = lerp(light.ambient, light.colour * 0.2, 0.5) * (0.85 + 0.4 * height);
        float3 emitted = shade + light.colour * phase * bands * 0.5;
#else
        float beer = max(exp(-lightDepth), exp(-lightDepth * 0.25) * 0.7);
        float powder = lerp(1.0, saturate(1.0 - exp(-lightDepth * 3.0)), _CloudPowder);
        float3 skylight = light.ambient * lerp(0.5, 1.0, height);
        float3 emitted = skylight + light.colour * phase * beer * powder;
#endif

        float stepTransmittance = exp(-optical);
        colour += transmittance * (1.0 - stepTransmittance) * emitted;
        transmittance *= stepTransmittance;
        if (transmittance < 0.01)
        {
            break;
        }
    }

    // Far clouds melt into the haze instead of ending in a line.
    float fade = 1.0 - smoothstep(0.55 * _CloudRange, _CloudRange, enter);
    fade *= smoothstep(0.015, 0.09, dir.y);
    scattered = colour * fade;
    return lerp(1.0, transmittance, fade);
}

// ---------------------------------------------------------------------------------------------------------------------
// Pass
// ---------------------------------------------------------------------------------------------------------------------

struct Attributes
{
    float4 positionOS : POSITION;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 dir : TEXCOORD0;
    float3 sunTransmittance : TEXCOORD1;
    float3 lightDirection : TEXCOORD2;
    float3 lightColour : TEXCOORD3;
};

Varyings Vert(Attributes input)
{
    Varyings output;
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    output.dir = input.positionOS.xyz;

    float3 sunDir = normalize(_CQ_SunDir.xyz);
    float3 transmitted = SunTransmittance(sunDir);
    output.sunTransmittance = transmitted;

    // Clouds stay lit by the sun until it is a little below the horizon, then by the moon.
    float sunWeight = saturate((sunDir.y + 0.04) / 0.07);
    float3 sunColour = transmitted / max(transmitted.r, 0.3) * _CloudLightStrength;
    output.lightColour = sunColour * sunWeight + _CQ_MoonColour.rgb * (1.0 - sunWeight);
    output.lightDirection = normalize(lerp(normalize(_CQ_MoonDir.xyz), sunDir, sunWeight));
    return output;
}

float4 Frag(Varyings input) : SV_Target
{
    float3 dir = normalize(input.dir);
    float3 sunDir = normalize(_CQ_SunDir.xyz);

    // Below the horizon the planet would be in the way, so the air is read as if looking along the ground.
    float3 airDir = normalize(float3(dir.x, max(dir.y, 0.002), dir.z));
    float3 sky = Atmosphere(airDir, sunDir);
    sky += _NightColour.rgb * lerp(1.0, 0.5, saturate(dir.y));

    // The glow that stays low on the horizon under a sun that has set, which single scattering barely reaches.
    float2 sunAcross = normalize(sunDir.xz + 1e-4);
    float2 viewAcross = normalize(dir.xz + 1e-4);
    float facing = saturate(dot(sunAcross, viewAcross) * 0.5 + 0.5);
    float afterglow = _CQ_Twilight * pow(facing, 3.0) * exp(-max(dir.y, 0.0) * 7.0);
    sky += _CQ_HazeColour.rgb * afterglow * _TwilightGlow;

    float haze = 1.0 - smoothstep(-0.006, 0.03, dir.y);
    sky = lerp(sky, _CQ_HazeColour.rgb, haze);

    float discCosine = cos(_SunDiscSize);
    float disc = smoothstep(discCosine, lerp(discCosine, 1.0, 0.35), dot(dir, sunDir));
    disc *= smoothstep(0.0, 0.012, dir.y);
    sky += input.sunTransmittance * _SunDiscPower * disc;

    UNITY_BRANCH
    if (_CQ_CloudsDisabled > 0.5)
        return float4(sky, 1.0);

    CloudLight light;
    light.direction = input.lightDirection;
    light.colour = input.lightColour;
    light.ambient = _CQ_Ambient.rgb * _CloudAmbient;
    float3 scattered;
    float skyShowing = MarchClouds(dir, input.positionCS.xy, light, scattered);
    sky = sky * skyShowing + scattered;

    return float4(sky, 1.0);
}

#endif
