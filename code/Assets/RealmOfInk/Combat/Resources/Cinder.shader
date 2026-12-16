Shader "RealmOfInk/Storm cloud"
{
    Properties { _Age ("Age", Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Age;
            CBUFFER_END
            struct Varying { float4 position:SV_POSITION; float3 at:TEXCOORD0; };
            Varying vert(float3 p:POSITION)
            {
                Varying o;
                o.at=p*2.;
                o.position=TransformObjectToHClip(p);
                return o;
            }
            float hash(float3 p)
            {
                p=frac(p*.1031);
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float noise3(float3 p)
            {
                float3 v=floor(p), f=frac(p);
                f=f*f*(3.-2.*f);
                float4 a=float4(hash(v),hash(v+float3(1,0,0)),hash(v+float3(0,1,0)),hash(v+float3(1,1,0)));
                v.z+=1;
                float4 b=float4(hash(v),hash(v+float3(1,0,0)),hash(v+float3(0,1,0)),hash(v+float3(1,1,0)));
                float4 c=lerp(a,b,f.z);
                return lerp(lerp(c.x,c.y,f.x),lerp(c.z,c.w,f.x),f.y);
            }
            half4 frag(Varying i):SV_Target
            {
                float3 eye=TransformWorldToObject(GetCameraPositionWS())*2.;
                float3 ray=normalize(i.at-eye);
                float3 middle=eye-ray*dot(eye,ray);
                float d=1.-dot(middle,middle);
                clip(d);
                float halfWidth=sqrt(d);
                float4 outColor=0;
                float seed=hash(float3(i.position.xy,0));
                [loop] for(int j=0;j<12;j++)
                {
                    float3 p=middle+ray*halfWidth*((j+seed)/6.-1.);
                    float3 q=3.45*p+float3(0,-_Age*2.4,0);
                    float grain=noise3(q)*.55+noise3(q*2.2)*.31+noise3(q*5.3)*.14;
                    float field=(.63-length(p))+.85*(grain-.47);
                    float heat=saturate(field*1.65+.62-1.64*_Age);
                    float a=saturate(field*2.85)*halfWidth*(1.-smoothstep(.4,1.,_Age));
                    float3 light=lerp(float3(.028,.037,.067),float3(.24,.108,.058),grain);
                    light+=float3(3.4,.37,.025)*heat*heat+float3(2.2,2.4,.78)*pow(heat,5.);
                    outColor+=(1.-outColor.a)*float4(light*a,a);
                    if(outColor.a>.98) break;
                }
                return outColor;
            }
            ENDHLSL
        }
    }
}
