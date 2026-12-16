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
            float _KangyuanPencil;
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
                // Real-time contour, tonal mapping and crossed hatch layers.
                if (_KangyuanPencil > .5)
                {
                    float shade = saturate(dot(tone,float3(.2126,.7152,.0722)));
                    float2 xy = i.pos.xy;
                    float2 phase = float2(xy.x + .64*xy.y, xy.y - .57*xy.x);
                    float2 hatch = smoothstep(.45,.93,sin(phase*float2(1.14,.95)));
                    float graphite = hatch.x*(1-shade) + hatch.y*saturate(.58-shade);
                    float contour = saturate(length(fwidth(i.normal))*2.7 + fwidth(i.depth)*.55);
                    float3 paper = float3(.96,.91,.78);
                    tone = lerp(tone,paper,.17+.12*shade)*(1-.32*graphite)*(1-.58*contour);
                }
                return half4(lerp(tone,float3(.95,.747,.52), smoothstep(17,57,i.depth)),1);
            }
            ENDHLSL
        }
    }
}
