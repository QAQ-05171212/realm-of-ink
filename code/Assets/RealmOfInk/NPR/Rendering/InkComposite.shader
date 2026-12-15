
Shader "RealmOfInk/InkComposite"
{
    Properties
    {
        _InkTexture("Ink Texture", 2D) = "black" {}
        _InkTransition("Ink Transition", Range(0, 1)) = 0
        _TransitionOrigin("Transition Origin", Vector) = (0, 0, 0, 0)
        _TransitionRadius("Transition Radius", Float) = 6
        _TransitionFeather("Transition Feather", Float) = 1.2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "InkComposite"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D_X(_BlitTexture);
            TEXTURE2D(_InkTexture);
            SAMPLER(sampler_InkTexture);

            float _InkTransition;
            float4 _TransitionOrigin;
            float _TransitionRadius;
            float _TransitionFeather;

            struct Attributes
            {
                uint vertexID : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.uv = GetFullScreenTriangleTexCoord(input.vertexID);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = UnityStereoTransformScreenSpaceTex(input.uv);

                half4 reality = SAMPLE_TEXTURE2D_X(
                    _BlitTexture,
                    sampler_LinearClamp,
                    uv
                );

                half4 ink = SAMPLE_TEXTURE2D(
                    _InkTexture,
                    sampler_InkTexture,
                    uv
                );

                float inkAmount = saturate(ink.a * _InkTransition);

                return lerp(reality, ink, inkAmount);
            }
            ENDHLSL
        }
    }
}
