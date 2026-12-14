Shader "Hidden/RealmOfInk/ShadowDepth"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite On ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4x4 _ROI_ShadowRasterVP, _ROI_WorldToShadowTexture;
            struct Varyings { float4 positionCS : SV_POSITION; float depth : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float4 world = float4(TransformObjectToWorld(positionOS), 1);
                o.positionCS = mul(_ROI_ShadowRasterVP, world);
                float4 shadow = mul(_ROI_WorldToShadowTexture, world);
                o.depth = shadow.z / shadow.w;
                return o;
            }
            float4 Frag(Varyings i) : SV_Target { return float4(saturate(i.depth), 0, 0, 1); }
            ENDHLSL
        }
    }
}
