Shader "RealmOfInk/InkComposite"
{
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
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "../Shaders/InkTransition.hlsl"
            // RenderGraph owns this texture, outside the material property sheet.
            TEXTURE2D_X(_InkTexture);
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 reality = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
                half4 ink = SAMPLE_TEXTURE2D_X(_InkTexture, sampler_LinearClamp, input.texcoord);
                return ROI_InkComposite(reality, ink);
            }
            ENDHLSL
        }
    }
}
