Shader "RealmOfInk/Combat/Pigment"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            CBUFFER_END
            struct Varying { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float depth:TEXCOORD1; };
            Varying vert(float3 pos:POSITION, float3 normal:NORMAL)
            {
                Varying o;
                o.pos = TransformObjectToHClip(pos);
                o.normal = TransformObjectToWorldNormal(normal);
                o.depth = distance(GetCameraPositionWS(),TransformObjectToWorld(pos));
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                float n = dot(i.normal,float3(-.43,.81,-.39));
                float3 tone = _Color.rgb * lerp(.47,1.16,saturate(n*.72+.43));
                return half4(lerp(tone,float3(.95,.747,.52), smoothstep(17,57,i.depth)),1);
            }
            ENDHLSL
        }
    }
}
