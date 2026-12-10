// Draws a mesh nudged across the screen by a few pixels, in one colour, using the stencil to keep clear of the pixels
// the mesh itself covers. One material marks those pixels (no colour, no offset); another draws the line around them.
Shader "CatQuarium/Selection Outline"
{
    Properties
    {
        _Colour ("Colour", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil comparison", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass ("Stencil operation", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
        _ColourMask ("Colour mask", Float) = 15
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+100" }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest [_ZTest]
            ColorMask [_ColourMask]

            Stencil
            {
                Ref 8
                ReadMask 8
                WriteMask 8
                Comp [_StencilComp]
                Pass [_StencilPass]
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Colour;
            // In pixels.
            float4 _Offset;

            float4 Vertex(float4 position : POSITION) : SV_POSITION
            {
                float4 clip = TransformObjectToHClip(position.xyz);
                clip.xy += _Offset.xy * 2.0 / _ScaledScreenParams.xy * clip.w;
                return clip;
            }

            half4 Fragment() : SV_Target
            {
                return _Colour;
            }
            ENDHLSL
        }
    }
}
