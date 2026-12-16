Shader "RealmOfInk/Ink wave"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varying { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            Varying vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                Varying o;
                o.position=TransformObjectToHClip(p);
                o.uv=uv;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                float d=i.uv.y;
                if(d<0) return half4(3.4,2.7,1.1,1);
                float phase=i.uv.x*23+_Time.y*8;
                float ripple=.55+.22*sin(phase)+.2*sin(phase*3.7-d*14);
                float a=pow(saturate(1-d),2)*saturate(ripple+.15);
                float3 color=lerp(float3(.01,.32,.98),float3(.06,2.5,2.2),1-d);
                return half4(color*a,a*.86);
            }
            ENDHLSL
        }
    }
}
