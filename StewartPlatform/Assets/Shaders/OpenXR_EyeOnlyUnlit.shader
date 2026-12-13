Shader "RP2040Robot/OpenXR/Eye Only Unlit"
{
    Properties
    {
        [Enum(Left, 0, Right, 1)] _VisibleEye ("Visible Eye", Float) = 0
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _Color ("Color", Color) = (1, 1, 1, 1)

        [Header(Draw Order)]
        // Set material.renderQueue to (2000 + this value) from script so that
        // overlapping copies can be drawn in a well-defined order.
        _QueueOffset ("Render Queue Offset", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [IntRange] _StencilRef ("Stencil Ref", Range(0, 255)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "EyeOnlyUnlit"
            Tags { "LightMode" = "UniversalForward" }

            ZTest [_ZTest]
            ZWrite [_ZWrite]
            Cull [_Cull]

            // Same-shader meshes are drawn in priority order. Once a pixel has
            // been written by a higher-priority (newer) mesh, the stencil test
            // rejects all lower-priority meshes at that pixel. Depth still
            // works normally against every other shader.
            Stencil
            {
                Ref [_StencilRef]
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            // Required for Single Pass Instanced and Multi-view stereo rendering.
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _VisibleEye;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = positionInputs.positionCS;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // unity_StereoEyeIndex: 0 = left eye, 1 = right eye.
                // Discarding here prevents the object from contributing to
                // the other eye's color and depth in the stereo target.
                if (unity_StereoEyeIndex != (uint)_VisibleEye)
                    discard;

                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _Color;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
