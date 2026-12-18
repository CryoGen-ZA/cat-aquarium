Shader "CatQuarium/Harbour Motes"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite sheet", 2D) = "white" {}

        [Header(Falling Leaves)]
        _LeafFallSpeed ("Fall Speed", Range(0, 3)) = 1
        [IntRange] _LeafDensity ("Leaf Density (leaves per tree)", Range(0, 34)) = 17
        _LeafWindStrength ("Wind Strength", Range(0, 2)) = 1
        _LeafRotationSpeed ("Rotation Speed", Range(0, 3)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _LeafFallSpeed;
                float _LeafDensity;
                float _LeafWindStrength;
                float _LeafRotationSpeed;
            CBUFFER_END

            float4 _CQAmbientTime; // Day progress and darkness, from DayLighting.
            float _CatQuariumNightWindows; // StreetLamps switches this with the bulbs.

            struct Particle
            {
                float3 centre : POSITION;
                float3 corner : TEXCOORD0; // Quad UV, plus a zero-based leaf number on Breeze.
                float4 motion : TEXCOORD1; // Kind, starting phase, cycles per second, seed.
                float4 size : TEXCOORD2;   // Width, height, travel, fade distance.
                half4 tint : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 colour : COLOR;
                half fog : TEXCOORD1;
            };

            // Quads in a cluster share a behaviour except for the splash paired with a fish.
            // Advance them analytically so re-entering view requires no catch-up simulation.
            Varyings Vert(Particle p)
            {
                UNITY_SETUP_INSTANCE_ID(p);
                Varyings o;
                float3 origin = TransformObjectToWorld(p.centre);
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float2 corner = p.corner.xy - .5;
                float seed = p.motion.w;
                int kind = (int)p.motion.x;
                // Instances of the same cluster should not all jump or flutter together.
                float2 site = TransformObjectToWorld(float3(0,0,0)).xz;
                float offset = 23.0 * frac(dot(site,float2(.1317,.3691)));
                float time = _Time.y + offset;
                float fallTime = kind == 0 ? _Time.y * _LeafFallSpeed + offset : time;
                float age = frac(fallTime * p.motion.z + p.motion.y);
                float angle = time + seed * TWO_PI;
                float night = _CQAmbientTime.y;
                float travel = p.size.z;
                float2 scale = p.size.xy;
                float turn = 0;
                int sprite = kind;
                float opacity = saturate(min(age, 1-age)*6);
                float light = lerp(1,.27,night);
                float distanceFade = saturate(4 - 4 * distance(origin, GetCameraPositionWS()) / p.size.w);
                if (kind <= 1) // Leaves and blossom
                {
                    float sway = .52;
                    float spin = angle;
                    if (kind == 0)
                    {
                        // All four vertices share the same number, even after mesh reordering.
                        opacity *= step(p.corner.z + .5, _LeafDensity);
                        sway = .31 * _LeafWindStrength;
                        spin = _Time.y * _LeafRotationSpeed + offset + seed * TWO_PI;
                    }
                    origin += float3(sway*sin(angle*1.6), -travel*age, sway*cos(angle));
                    turn = spin * 1.7;
                    scale.x *= .32 + .68 * abs(cos(2.3*spin));
                }
                else if (kind == 2 || kind == 3) // Pollen and fireflies
                {
                    origin += float3(sin(angle*.71), .45*sin(angle*1.64), cos(angle*.84)) * travel;
                    if (kind == 3)
                    {
                        opacity *= night * (.55+.45*sin(angle*3));
                        light = 2.3;
                    }
                    else opacity *= 1-night;
                }
                else if (kind == 4 || kind == 5 || kind == 13) // Butterflies, lamp moths and flies
                {
                    float speed = kind == 4 ? 1.35 : 4.8;
                    float a = angle * speed;
                    origin += travel * float3(sin(a), .37*sin(a*2.74), .74*cos(a*1.43));
                    turn = .58 * sin(a*2);
                    scale.x *= .19 + .81*abs(sin(angle*speed*9));
                    if (kind == 4) opacity *= 1-night;
                    if (kind == 5)
                    {
                        opacity *= _CatQuariumNightWindows;
                        light = 1.22;
                    }
                }
                else if (kind == 6 || kind == 14) // Fountain droplets and surf
                {
                    sprite = 6;
                    origin.y += 4*age*(1-age)*travel;
                    origin.xz += float2(sin(6.28*seed),cos(6.28*seed))*age*travel;
                    turn = .5*sin(angle);
                }
                else if (kind == 7 || kind == 8) // The ring starts at the end of the leap.
                {
                    float elapsed = age / p.motion.z;
                    float3 course = TransformObjectToWorldDir(float3(1,0,0));
                    if (kind == 7)
                    {
                        float t = saturate(elapsed/.72);
                        opacity = saturate(min(t,1-t)*14);
                        origin += course*((t-.5)*travel);
                        origin.y += 2.35*t*(1-t) - .055;
                        float facing = dot(course,right) < 0 ? -1 : 1;
                        right *= facing;
                        turn = atan(1.5-3*t);
                    }
                    else
                    {
                        float t = saturate((elapsed-.68)/1.6);
                        opacity = saturate(t*16)*(1-t);
                        origin += course * (.5*travel);
                        right = float3(1,0,0);
                        up = float3(0,0,1);
                        scale *= .14+t;
                    }
                }
                else if (kind == 9) // Chimney smoke
                {
                    origin.y += travel*age;
                    origin.x += 1.13*age*age+.09*sin(angle);
                    scale *= .22+age;
                    turn = .41*angle;
                    opacity *= 1-age;
                }
                else if (kind == 10) // Dawn haze
                {
                    opacity *= (1-smoothstep(.04,.25,_CQAmbientTime.x))*(1-night);
                    opacity *= smoothstep(1.5,6,distance(origin, GetCameraPositionWS()));
                    origin.x += travel*(age-.5);
                }
                else if (kind == 11) // Broad flames and small airborne sparks
                {
                    if (travel < .6)
                    {
                        float pulse = sin(7*angle) + .45*sin(13*angle);
                        float tip = p.corner.y;
                        sprite = seed < .5 ? 14 : 15;
                        scale.y *= .98 + .21*pulse + .18*seed;
                        origin.y += .105 + age*travel*.51;
                        origin += right * (tip*.105*sin(6*angle+age*3));
                        scale.x *= 2.14-.66*age;
                        light = 1.32;
                        p.tint.rgb = half3(1,1,1);
                    }
                    else
                    {
                        origin.y += age*travel*1.5;
                        origin.xz += .14*float2(sin(angle*3),cos(angle*2));
                        light = 2.1;
                        scale *= .44*(1-age);
                    }
                }
                else if (kind == 12) // A sheet follows the slope of the spillway.
                {
                    origin += TransformObjectToWorldDir(float3(0,-.77,1))*(travel*(age-.5));
                    right = TransformObjectToWorldDir(float3(1,0,0));
                    up = TransformObjectToWorldDir(float3(0,-.77,1));
                }
                else // Soft splash clouds
                {
                    sprite = 9;
                    origin.y += travel * age;
                    scale *= .48+age;
                }

                float alpha = opacity*distanceFade*p.tint.a;
                float s,c;
                sincos(turn,s,c);
                float2 q = mul(float2x2(c,-s,s,c),corner*scale);
                float3 world = origin + (right*q.x+up*q.y)*step(.002,alpha);
                o.vertex = TransformWorldToHClip(world);
                o.uv = (float2(sprite & 3,sprite >> 2)+lerp(.025,.975,p.corner.xy))*.25;
                o.colour = half4(p.tint.rgb*light,alpha);
                o.fog = ComputeFogFactor(o.vertex.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv)*i.colour;
                col.rgb = MixFog(col.rgb,i.fog);
                return col;
            }
            ENDHLSL
        }
    }
}
