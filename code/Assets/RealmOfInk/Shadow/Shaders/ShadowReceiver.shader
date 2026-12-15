Shader "RealmOfInk/Shadow/Validation Receiver"
{
    Properties { _BaseColor("Colour", Color) = (.65,.55,.38,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ShadowSampling.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o; o.world = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normalOS); return o;
            }
            float4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float diffuse = saturate(dot(n, _ROI_ShadowLightDirection.xyz));
                // Independent validation material; module 03 owns the final Phong/Gouraud shaders.
                float3 ambient = _BaseColor.rgb * .22;
                float3 direct = _BaseColor.rgb * diffuse * _ROI_ShadowLightColor.rgb;
                return float4(ROI_ApplyShadow(i.world, n, ambient, direct), 1);
            }
            ENDHLSL
        }
    }
}
