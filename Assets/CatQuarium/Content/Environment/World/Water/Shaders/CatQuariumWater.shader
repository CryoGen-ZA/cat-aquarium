// Stylised water for the nature reserve (URP, forward/forward+).
//
//  * Flow map: one world-space texture (see _FlowRect) carries the whole water network. RG = direction * speed
//    (0.5 = still), B = painted foam. Normals and foam are advected with the classic two-phase cross-fade, so the
//    water streams from the dam down the river and out into the sea without pulsing.
//  * Depth: colour, transparency, refraction and shore foam come from the scene depth / opaque textures. When the
//    active pipeline asset has either of them off, the global keyword _CQ_WATER_SIMPLE (see WaterQuality) switches to
//    a flat tinted fallback.
//  * Ocean waves (_WAVES): a shoreward swell that shoals, steepens and breaks as the water gets shallow, followed by
//    a swash that runs up the sand. The mesh carries the sea-bed depth (uv1.x), the integrated wave phase (uv1.y), the
//    wave mask (uv0.x) and the local wave number (uv0.y); the wave runs along _WaveDir (xz).
Shader "CatQuarium/Water"
{
    Properties
    {
        [Header(Colour)]
        _ShallowColor ("Shallow colour", Color) = (0.30, 0.75, 0.70, 1)
        _DeepColor ("Deep colour", Color) = (0.09, 0.40, 0.52, 1)
        _DepthMax ("Depth of full deep colour (m)", Float) = 3
        _DepthBanding ("Depth band strength", Range(0, 1)) = 0.65
        _Clarity ("Clarity: depth where the bed fades out (m)", Float) = 1.8
        _MaxVisibility ("Bed visibility at the surface", Range(0, 1)) = 0.5
        _ShoreFade ("Shoreline fade (m)", Float) = 0.12

        [Header(Surface)]
        [NoScaleOffset] _NormalMap ("Ripple normal map", 2D) = "bump" {}
        _NormalTiling ("Ripple tiling (1/m)", Float) = 0.22
        _NormalStrength ("Ripple strength", Range(0, 2)) = 0.3
        _RippleHighlight ("Ripple highlights", Range(0, 1)) = 0.22
        _IdleScroll ("Idle ripple drift (xz m/s)", Vector) = (0.06, 0.03, 0, 0)
        _ReflectionStrength ("Reflection strength", Range(0, 1)) = 0.22
        _ReflectionRoughness ("Reflection roughness", Range(0, 1)) = 0.52
        _SpecPower ("Sun glint power", Float) = 480
        _SpecIntensity ("Sun glint intensity", Float) = 0.45
        _Refraction ("Refraction", Range(0, 0.2)) = 0.018
        _LightFloor ("Minimum light (night)", Range(0, 1)) = 0.12

        [Header(Foam)]
        [NoScaleOffset] _FoamTex ("Foam (R cells, G soft noise)", 2D) = "white" {}
        _FoamColor ("Foam colour", Color) = (0.95, 0.98, 1, 1)
        _FoamTiling ("Foam tiling (1/m)", Float) = 0.35
        _FoamEdge ("Shore foam width (m)", Float) = 0.28
        _FoamEdgeStrength ("Shore foam strength", Range(0, 1)) = 0.8

        [Header(Flow map)]
        [NoScaleOffset] _FlowMap ("Flow map (RG dir*speed, B foam)", 2D) = "gray" {}
        _FlowRect ("Flow map world rect (x0, z0, sizeX, sizeZ)", Vector) = (0, 0, 600, 600)
        _FlowSpeed ("Flow speed (m/s at map speed 1)", Float) = 2.2
        _FlowCycle ("Flow cycle (s)", Float) = 1.4
        _FlowStrength ("Flow map influence", Range(0, 1)) = 1

        [Header(River mouth)]
        _Mouth ("Mouth centre (world XYZ) and X half width (m)", Vector) = (0, 0, 0, 0)
        _Upstream ("Blend distance upstream (XZ metres)", Vector) = (0, 0, 0, 0)

        [Header(Ocean waves)]
        [Toggle(_WAVES)] _Waves ("Ocean waves", Float) = 0
        _WaveDir ("Wave travel direction (xz)", Vector) = (0, 1, 0, 0)
        _WaveAmp ("Offshore wave height (m)", Float) = 0.4
        _WaveOmega ("Wave angular speed (rad/s)", Float) = 1.45
        _BreakDepth ("Breaking depth (m)", Float) = 1.3
        _SwashAmp ("Swash run-up (m)", Float) = 0.55
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local _WAVES
            #pragma multi_compile_fragment _ _CQ_WATER_SIMPLE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_FoamTex);
            SAMPLER(sampler_FoamTex);
            TEXTURE2D(_FlowMap);
            SAMPLER(sampler_FlowMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float4 _IdleScroll;
                float4 _FlowRect;
                float4 _WaveDir;
                float4 _Mouth;
                float4 _Upstream;
                float _DepthMax;
                float _DepthBanding;
                float _Clarity;
                float _MaxVisibility;
                float _ShoreFade;
                float _NormalTiling;
                float _NormalStrength;
                float _RippleHighlight;
                float _ReflectionStrength;
                float _ReflectionRoughness;
                float _SpecPower;
                float _SpecIntensity;
                float _Refraction;
                float _LightFloor;
                float _FoamTiling;
                float _FoamEdge;
                float _FoamEdgeStrength;
                float _FlowSpeed;
                float _FlowCycle;
                float _FlowStrength;
                float _WaveAmp;
                float _WaveOmega;
                float _BreakDepth;
                float _SwashAmp;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 waveData : TEXCOORD1; // x phase, y bed depth, z wave mask, w wave number
                half fogFactor : TEXCOORD2;
                half2 mouth : TEXCOORD3; // x surface coverage, y suspended silt over the sandbar
            };

            // ---------------------------------------------------------------------------------------------
            // ocean wave model (shared by the vertex and fragment stage)

            float WaveAmpAt(float depth, float mask)
            {
                float shoal = 1.0 + 1.3 * (1.0 - smoothstep(1.0, 8.0, depth));
                float a = _WaveAmp * shoal * mask;
                return min(a, max(0.0, depth * 0.5 + 0.1)); // a wave cannot be higher than the water allows
            }

            float WaveSharpAt(float depth)
            {
                return 1.0 - smoothstep(0.8, 6.0, depth);
            }

            float WaveHeight(float theta, float amp, float sharp)
            {
                return amp * (sin(theta) - 0.28 * sharp * cos(2.0 * theta));
            }

            float SwashSaw(float a)
            {
                // quick surge, slow drain
                float rise = smoothstep(0.0, 0.18, a);
                float fall = 1.0 - smoothstep(0.18, 1.0, a);
                return rise * fall;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(input.positionOS.xyz);
                o.waveData = float4(input.uv1.y, input.uv1.x, input.uv0.x, input.uv0.y);
                float coverage = 1.0;
                float silt = 0.0;
                // The river draws over the sea. Fade in along the current, starting just inside
                // the stepped mesh edge. Keep waves outside the channel at full strength.
                if (_Mouth.w > 0.0)
                {
                    float2 offset = p.xz - _Mouth.xz;
                    float2 axis = _Upstream.xy;
                    float along = dot(offset, axis) / max(dot(axis, axis), 0.0001);
                    // The mouth cuts diagonally across the beach, then the river turns north.
                    float channel = 1.0 - smoothstep(_Mouth.w, _Mouth.w * 1.5, abs(offset.x));
                    float sheltered = channel * smoothstep(-1.4, 0.0, along);
                    silt = sheltered * (1.0 - smoothstep(1.0, 2.0, along));
                    #if defined(_WAVES)
                        o.waveData.z *= 1.0 - sheltered;
                        // Retire the underlying layer at the upstream end of the overlap.
                        coverage = 1.0 - channel * smoothstep(0.8, 1.4, along);
                    #else
                        // The east bank rises faster than the centre. Keep the water at its collider height.
                        float rise = smoothstep(0.15, 0.4, p.y - _Mouth.y);
                        coverage = lerp(1.0, max(smoothstep(0.0, 1.0, along), rise), channel);
                    #endif
                }
                #if defined(_WAVES)
                    float depth = input.uv1.x;
                    float mask = o.waveData.z;
                    float theta = input.uv1.y - _WaveOmega * _Time.y;
                    float amp = WaveAmpAt(depth, mask);
                    float sharp = WaveSharpAt(depth);
                    p.y += WaveHeight(theta, amp, sharp);
                    // gerstner-style bunching of the crests
                    float2 dir = normalize(_WaveDir.xy);
                    float2 fwd = dir * (0.7 * amp * cos(theta));
                    p.x += fwd.x;
                    p.z += fwd.y;
                    // swash: a sheet of water that surges up the beach after each crest
                    float aS = frac((theta - 1.5708) / 6.28318);
                    p.y += _SwashAmp * mask * SwashSaw(aS) * (1.0 - smoothstep(0.0, 1.2, depth));
                #endif
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.mouth = half2(coverage, silt);
                return o;
            }

            // ---------------------------------------------------------------------------------------------


            float2 SampleNormalXY(float2 uv)
            {
                float4 c = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv);
                // the generated map stores the tangent-space normal as RGB, not DXT5nm
                return c.xy * 2.0 - 1.0;
            }

            float2 FoamUV(float2 positionXZ)
            {
                // Stretch the highlights and stagger adjacent rows after applying the current in world space.
                float2 uv = positionXZ * _FoamTiling * float2(0.46, 1.25);
                uv.x += uv.y * 0.27;
                return uv;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 posWS = input.positionWS;
                float3 V = normalize(GetWorldSpaceViewDir(posWS));
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float t = _Time.y;

                // ---- flow map ---------------------------------------------------------------------------
                float2 fuv = (posWS.xz - _FlowRect.xy) / _FlowRect.zw;
                float4 fm = SAMPLE_TEXTURE2D_LOD(_FlowMap, sampler_FlowMap, fuv, 0);
                float inMap = step(0.0, fuv.x) * step(fuv.x, 1.0) * step(0.0, fuv.y) * step(fuv.y, 1.0);
                float2 flow = (fm.rg * 2.0 - 1.0) * inMap * _FlowStrength;
                float paintedFoam = fm.b * inMap;
                float speed = saturate(length(flow));

                // two-phase advection
                float jitter = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, posWS.xz * 0.043).g;
                float cyc = max(_FlowCycle, 0.1);
                float tt = t / cyc + jitter;
                float ph0 = frac(tt);
                float ph1 = frac(tt + 0.5);
                float w0 = 1.0 - abs(1.0 - 2.0 * ph0);
                float w1 = 1.0 - abs(1.0 - 2.0 * ph1);
                float2 adv0 = flow * _FlowSpeed * ph0 * cyc;
                float2 adv1 = flow * _FlowSpeed * ph1 * cyc;

                float2 nuv = posWS.xz * _NormalTiling;
                float2 n0 = SampleNormalXY(nuv - adv0 * _NormalTiling);
                float2 n1 = SampleNormalXY(nuv - adv1 * _NormalTiling + 0.37);
                float2 nFlow = n0 * w0 + n1 * w1;
                float2 nIdle = SampleNormalXY(nuv * 1.7 + _IdleScroll.xy * t * _NormalTiling * 4.0)
                    + SampleNormalXY(nuv * 0.8 - _IdleScroll.xy * 0.7 * t * _NormalTiling * 4.0 + 0.5);
                // a large, slow layer hides the tiling; everything fades out with distance so the horizon stays calm
                float2 nBig = SampleNormalXY(nuv * 0.23 + _IdleScroll.xy * t * _NormalTiling * 1.5);
                float camDist = length(_WorldSpaceCameraPos - posWS);
                float nFade = lerp(1.0, 0.12, smoothstep(40.0, 260.0, camDist));
                float moving = saturate(speed * 2.5);
                float2 nXY = (lerp(nIdle * 0.5, nFlow, moving) * 0.55 + nBig * 0.8) * _NormalStrength * nFade;

                float3 N = float3(nXY.x, 1.0, nXY.y);

                // ---- ocean swell ------------------------------------------------------------------------
                float breakFoam = 0.0;
                float surfFoam = 0.0;
                #if defined(_WAVES)
                    float wDepth = input.waveData.y;
                    float wMask = input.waveData.z;
                    float wK = input.waveData.w;
                    float theta = input.waveData.x - _WaveOmega * t;
                    float amp = WaveAmpAt(wDepth, wMask);
                    float sharp = WaveSharpAt(wDepth);
                    float slope = amp * wK * (cos(theta) + 0.56 * sharp * sin(2.0 * theta));
                    float2 wdir = normalize(_WaveDir.xy);
                    N.x -= wdir.x * slope;
                    N.z -= wdir.y * slope;

                    float2 sdir = wdir * t * 0.35;
                    float foamCells = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, posWS.xz * _FoamTiling - sdir).r;
                    float b = (1.0 - smoothstep(_BreakDepth * 0.7, _BreakDepth * 1.7, wDepth)) * wMask;
                    float a = frac((theta - 1.0708) / 6.28318 + (jitter - 0.5) * 0.14);
                    float trail = smoothstep(0.0, 0.06, a) * (1.0 - smoothstep(0.06, 0.34, a));
                    breakFoam = b * smoothstep(0.48, 0.68, trail * 0.65 + foamCells * 0.42);
                    float bubbles = smoothstep(0.76, 0.90, foamCells + (jitter - 0.5) * 0.65);
                    surfFoam = (1.0 - smoothstep(0.25, 2.2, wDepth)) * wMask * bubbles * 0.55;
                #endif

                N = normalize(N);

                // ---- depth, refraction ------------------------------------------------------------------
                float depthV = 6.0;
                float3 scene = float3(0, 0, 0);
                float2 uvR = screenUV;
                #if !defined(_CQ_WATER_SIMPLE)
                    float2 refractOffset = N.xz * _Refraction * saturate(1.0 / (1.0 + camDist * 0.03));
                    uvR = screenUV + refractOffset;
                    float rawDepth = SampleSceneDepth(uvR);
                    float surfEye = input.positionCS.w;
                    if (LinearEyeDepth(rawDepth, _ZBufferParams) < surfEye)
                    {
                        // something stands in front of the water at the distorted position: do not smear it
                        uvR = screenUV;
                        rawDepth = SampleSceneDepth(uvR);
                    }

                    #if UNITY_REVERSED_Z
                        bool farPlane = rawDepth <= 1e-5;
                    #else
                        bool farPlane = rawDepth >= 1.0 - 1e-5;
                    #endif
                    float3 scenePos = ComputeWorldSpacePosition(uvR, rawDepth, UNITY_MATRIX_I_VP);
                    depthV = farPlane ? 40.0 : clamp(posWS.y - scenePos.y, 0.0, 40.0);
                    scene = SampleSceneColor(uvR);
                #else
                    scene = _ShallowColor.rgb;
                    depthV = 2.0;
                #endif

                // ---- lighting ---------------------------------------------------------------------------
                float4 shadowCoord = TransformWorldToShadowCoord(posWS);
                Light light = GetMainLight(shadowCoord);
                half3 ambient = SampleSH(half3(0, 1, 0));
                half3 lit = max(ambient + light.color * light.shadowAttenuation * saturate(light.direction.y) * 0.65, _LightFloor);
                lit = min(lit, 1.25);

                // Soft transitions keep the bands stable as the surface moves over the bed.
                // Soften the submerged step at the wading bar without moving the visible shoreline.
                float silt = input.mouth.y * smoothstep(0.15, 0.5, depthV);
                float colourDepth = lerp(depthV, 0.85, silt);
                float depth01 = saturate(colourDepth / max(_DepthMax, 0.01));
                float bands = 0.32 * smoothstep(0.10, 0.18, depth01)
                            + 0.38 * smoothstep(0.36, 0.46, depth01)
                            + 0.30 * smoothstep(0.72, 0.86, depth01);
                float deep = lerp(depth01, bands, _DepthBanding);
                half3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, deep) * lit;
                float vis = exp(-colourDepth / max(_Clarity, 0.01)) * _MaxVisibility;
                half3 bed = scene * lerp(half3(1, 1, 1), _ShallowColor.rgb * 1.6, depth01);
                bed = lerp(bed, _FoamColor.rgb * lit * 0.55, silt);
                half3 col = lerp(waterCol, bed, vis);
                #if defined(_WAVES)
                    // Keep the rolling crests distinct even with a matte surface.
                    float crest = smoothstep(0.58, 0.98, sin(theta) + (jitter - 0.5) * 0.6);
                    crest *= wMask * (1.0 - smoothstep(30.0, 120.0, camDist));
                    col = lerp(col, _ShallowColor.rgb * lit, 0.20 * crest);
                #endif

                // Leave the sky in broad shapes instead of tracing each tiny ripple at grazing angles.
                float ndv = saturate(lerp(V.y, dot(N, V), 0.3));
                float fresnel = 1.0 - smoothstep(0.0, 0.58, ndv);
                half3 refl = GlossyEnvironmentReflection(reflect(-V, N), _ReflectionRoughness, 1.0h, true);
                col = lerp(col, refl, fresnel * _ReflectionStrength);

                float3 H = normalize(light.direction + V);
                float glint = pow(saturate(dot(N, H)), _SpecPower);
                float softness = clamp(fwidth(glint) * 0.5, 0.14, 0.42);
                float spec = smoothstep(0.58 - softness, 0.58 + softness, glint) * _SpecIntensity;
                col += light.color * light.shadowAttenuation * spec * (1.0 - surfFoam);

                // ---- ripple highlights and foam ---------------------------------------------------------
                // Share the two flow samples. The soft green channel gives elongated patches of light,
                // while the red cells break up foam. Still water drifts without a visible phase change.
                float2 surface = posWS.xz - _IdleScroll.xy * t;
                float2 warp = (jitter - 0.5) * float2(0.64, 0.42) + nBig * 0.045;
                float2 f0 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, FoamUV(surface - adv0) + warp).rg;
                float2 f1 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, FoamUV(surface - adv1) + warp + 0.61 * moving).rg;
                float2 pattern = f0 * w0 + f1 * w1;
                float strokes = smoothstep(0.735, 0.815, pattern.g + (jitter - 0.5) * 0.35);
                float highlight = strokes * _RippleHighlight * (1.0 - smoothstep(10.0, 58.0, camDist));
                col = lerp(col, _FoamColor.rgb * lit, highlight);

                float foamTex = pattern.r;
                float shore = depthV / max(_FoamEdge, 0.01) + (foamTex - 0.5) * 0.45 + (pattern.g - 0.5) * 0.8;
                float edge = 1.0 - smoothstep(0.25, 0.65, shore);
                edge *= _FoamEdgeStrength * smoothstep(0.0, 0.02, depthV);
                float foamThr = 1.0 - paintedFoam * 0.8;
                float painted = smoothstep(foamThr - 0.08, foamThr + 0.08, foamTex) * smoothstep(0.02, 0.2, paintedFoam);
                float foam = saturate(max(max(edge, painted), max(breakFoam, surfFoam)));
                col = lerp(col, _FoamColor.rgb * lit, foam);

                float alpha = saturate(depthV / max(_ShoreFade, 0.001));
                #if defined(_CQ_WATER_SIMPLE)
                    alpha = max(alpha * lerp(0.82, 1.0, silt), foam);
                #endif
                alpha = saturate(max(alpha, foam * smoothstep(0.0, 0.03, depthV)));

                col = MixFog(col, input.fogFactor);
                return half4(col, alpha * input.mouth.x);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
