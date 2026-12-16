Shader "RealmOfInk/Combat/Pigment"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1)
        _VertexPigment ("Vertex pigments",Float)=0
        _Resonance ("Light",Float)=0
        _NightSurface ("Night surface", Float)=0 }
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _VertexPigment;
            float _Resonance;
            float _NightSurface;
            CBUFFER_END
            float _KangyuanPencil;
            struct Varying { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float depth:TEXCOORD1; float4 pigment:COLOR; float3 world:TEXCOORD2; };
            Varying vert(float3 pos:POSITION, float3 normal:NORMAL,float4 pigment:COLOR)
            {
                Varying o;
                o.pigment=pigment;
                o.world=TransformObjectToWorld(pos);
                o.pos = TransformObjectToHClip(pos);
                o.normal = TransformObjectToWorldNormal(normal);
                o.depth = distance(GetCameraPositionWS(),TransformObjectToWorld(pos));
                return o;
            }
            float rainHash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.11369,.13787));
                v+=dot(v,v.yzx+19.19);
                return frac((v.x+v.y)*v.z);
            }
            float rain(float2 p,float t)
            {
                p.x+=p.y*.09;
                float seed=rainHash(float2(floor(p.x),5.));
                p.y+=t*(1.4+seed);
                float streak=1.-smoothstep(.01,.05,abs(frac(p.x)-.08-.84*seed));
                return streak*saturate(1.-abs(frac(p.y)-.5)*10.)*step(.65,rainHash(floor(p)));
            }
            half4 frag(Varying i):SV_Target
            {
                float n = dot(i.normal,float3(-.43,.81,-.39));
                float3 tone = _Color.rgb * lerp(.47,1.16,saturate(n*.72+.43));
                if(_VertexPigment>.5){
                    float3 base=SRGBToLinear(i.pigment.rgb);
                    float3 view=normalize(GetCameraPositionWS()-i.world);
                    float edge=pow(1.-saturate(abs(dot(normalize(i.normal),view))),3.);
                    tone=base*(.65+.48*saturate(n))+.14*edge*float3(.3,.8,.95);
                    tone+=_Resonance*float3(.02,.84,1);
                    tone+=base*i.pigment.a*(1.32+.42*sin(i.world.y*6.-_Time.y*4.));
                }
                if(i.world.y>120.)
                {
                    float3 ray=normalize(i.world-GetCameraPositionWS());
                    float2 uv=i.world.xz;
                    float3 neon=uv.x<0?float3(.01,.72,1.):float3(1.,.02,.22);
                    if(_NightSurface>3.5)
                    {
                        float horizon=pow(saturate(1.-ray.y),4.);
                        tone=lerp(float3(.002,.003,.027),float3(.18,.085,.25),horizon);
                        tone+=float3(.01,.05,.075)*sin(ray.x*8.+ray.z*3.)*horizon;
                    }
                    else if(_NightSurface>2.5)
                    {
                        float2 tile=uv*float2(1.8,3.6);
                        tile.x+=.5*floor(tile.y);
                        float2 seam=smoothstep(.012,.04,abs(frac(tile)-.5)*-1.+.5);
                        float ripple=rainHash(floor(uv*float2(19.,50.)))+.4*sin(uv.y*51.+sin(uv.x*27.)+_Time.y*2.);
                        float wet=exp(-2.8*abs(abs(uv.x)-3.68+.17*ripple));
                        tone*=.48+seam.x*seam.y*(1.+rainHash(floor(tile)));
                        tone+=neon*wet*(.25+.16*ripple);
                        tone+=float3(.36,.19,.052)*exp(-abs(uv.x+.35*ripple))*(.17+.25*ripple);
                    }
                    else if(_NightSurface>1.5)
                    {
                        tone*=.34+.64*i.pigment.a;
                        tone+=float3(.038,.012,.08)*saturate(1.-(i.world.y-160.)*.04);
                    }
                    else if(_NightSurface>.5)
                    {
                        float2 brick=float2((i.world.x+i.world.z)*3.,i.world.y*7.);
                        brick.x+=floor(brick.y)*.5;
                        float2 seam=min(frac(brick),1.-frac(brick));
                        float stone=.45+.55*smoothstep(.025,.085,min(seam.x,seam.y));
                        float diffuse=.2+.24*rainHash(floor(brick));
                        tone*=lerp(diffuse*stone+.04,i.pigment.g+.45,i.pigment.a);
                        tone+=.033*neon*exp(-.78*abs(abs(uv.x)-7.2));
                    }
                    else if(_VertexPigment>.5)
                    {
                        float3 nrm=normalize(i.normal);
                        float spec=pow(saturate(dot(nrm,normalize(float3(.43,.83,-.33)-ray))),28.);
                        tone+=float3(.91,.72,.4)*spec*.48;
                        tone+=neon*pow(1.-saturate(abs(dot(ray,nrm))),4.)*.15;
                    }
                    if(_NightSurface<3.5)
                        tone=lerp(tone,float3(.057,.032,.12),.8*smoothstep(22.,75.,i.depth));
                    if(i.depth>2.)
                    {
                        float2 sky=float2(atan2(ray.x,ray.z),ray.y)*float2(54.,4.);
                        float drops=rain(sky,_Time.y)+.55*rain(sky*1.57+20.,_Time.y*1.2);
                        tone+=float3(.25,.69,.84)*drops*.55;
                    }
                }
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
                return half4(lerp(tone,float3(.95,.747,.52), smoothstep(17,57,i.depth)*(1.-_VertexPigment)*step(i.world.y,120.)),1);
            }
            ENDHLSL
        }
    }
}
