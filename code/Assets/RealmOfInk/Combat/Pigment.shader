Shader "RealmOfInk/Combat/Pigment"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1)
        _VertexPigment ("Vertex pigments",Float)=0
        _Resonance ("Light",Float)=0
        _NightSurface ("Night surface", Float)=0
        _Albedo ("Diffuse",2D)="white"{}
        _Relief ("Normal",2D)="gray"{}
        _Occlusion ("AO, roughness, metal",2D)="white"{}
        _RainImage ("Reflected courtyard",2D)="black"{}
        _Flare ("Flare",Float)=0
        _Reflect ("Reflection",Float)=0
        _Impact ("Star hit",Vector)=(0,0,2,0) }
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
            float _Reflect;
            float _Flare;
            float4 _Impact;
            CBUFFER_END
            TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo);
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
            TEXTURE2D(_Occlusion); SAMPLER(sampler_Occlusion);
            TEXTURE2D(_RainImage); SAMPLER(sampler_RainImage);
            float _KangyuanPencil;
            float3 _KangyuanSolarOrigin;
            float4 _StormFlash;
            float4 _CampusBase;
            struct Varying { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float depth:TEXCOORD1; float4 pigment:COLOR; float3 world:TEXCOORD2; float4 screen:TEXCOORD3; float2 badge:TEXCOORD4; };
            Varying vert(float3 pos:POSITION, float3 normal:NORMAL,float4 pigment:COLOR)
            {
                Varying o;
                o.badge=pos.xy+.5;
                if(_NightSurface>5.5 && _NightSurface<6.5)
                {
                    float wing=smoothstep(.28,2.7,abs(pos.x))*smoothstep(-1.1,.12,pos.y);
                    float stroke=wing*.32*sin(_Time.y*3.1);
                    pos.y+=stroke;
                    pos.z-=abs(stroke)*.56;
                }
                o.pigment=pigment;
                o.world=TransformObjectToWorld(pos);
                o.pos = TransformObjectToHClip(pos);
                o.screen=ComputeScreenPos(o.pos);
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
                if(_CampusBase.w>.5)
                {
                    float3 ray=normalize(i.world-GetCameraPositionWS());
                    float2 uv=float2(_CampusBase.z-i.world.z,i.world.x-_CampusBase.x);
                    float3 neon=uv.x<0?float3(.01,.72,1.):float3(1.,.02,.22);
                    if(_NightSurface>6.5)
                    {
                        float4 mark=SAMPLE_TEXTURE2D(_Albedo,sampler_Albedo,i.badge);
                        clip(mark.a-.28);
                        return half4(1.6,1.52,1.27,1);
                    }
                    else if(_NightSurface>5.5)
                    {
                        float3 l=normalize(float3(.6,.68,-.42)-ray);
                        float spec=pow(saturate(abs(dot(normalize(i.normal),l))),24.);
                        float aureole=pow(1.-saturate(abs(dot(ray,normalize(i.normal)))),2.);
                        tone=tone*float3(1.85,1.34,.91)+float3(1.,.5,.09)*(spec*2.5+aureole*.48);
                    }
                    else if(_NightSurface>4.5)
                    {
                        float2 tex=float2(i.world.x+i.world.z,i.world.y*.6);
                        float3 bark=SAMPLE_TEXTURE2D(_Albedo,sampler_Albedo,tex).rgb;
                        float2 slope=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,tex).rg*2.-1.;
                        if(i.pigment.r>i.pigment.g && i.pigment.r<.3)
                            tone=bark*float3(.27,.21,.28)*(.8+.48*slope.x);
                        else
                        {
                            float canopy=.18+.16*saturate(n)+.3*smoothstep(3.,8.,i.world.y);
                            tone*=float3(.52,.69,.87)*canopy;
                            if(i.pigment.r>i.pigment.g*2.) tone.r*=2.8;
                        }
                        tone+=neon*(.038+.03*slope.y)*pow(saturate(1.-abs(dot(i.normal,ray))),3.);
                    }
                    else if(_NightSurface>3.5)
                    {
                        float horizon=pow(saturate(1.-ray.y),4.);
                        tone=lerp(float3(.002,.003,.027),float3(.18,.085,.25),horizon);
                        tone+=float3(.01,.05,.075)*sin(ray.x*8.+ray.z*3.)*horizon;
                    }
                    else if(_NightSurface>2.5)
                    {
                        float2 tex=uv*.29;
                        float3 rock=SAMPLE_TEXTURE2D(_Albedo,sampler_Albedo,tex).rgb;
                        float2 slope=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,tex).rg*2.-1.;
                        float2 arm=SAMPLE_TEXTURE2D(_Occlusion,sampler_Occlusion,tex).rg;
                        float2 cell=uv*2.6;
                        float phase=frac(_Time.y*1.5+rainHash(floor(cell)));
                        float2 delta=frac(cell)-.5;
                        float ripple=sin((length(delta)-phase*.43)*55.)*(1.-phase)
                                     *saturate(1.-abs(length(delta)-phase*.43)*9.);
                        float2 center=i.world.xz-_Impact.xy;
                        float ring=exp(-12.*abs(length(center)-_Impact.z*4.))*saturate(1.-_Impact.z)*_Impact.w;
                        float2 distortion=slope*float2(.023,.049)+delta*ripple*.033+center*ring*.012;
                        float2 screen=i.screen.xy/i.screen.w;
                        float3 reflected=SAMPLE_TEXTURE2D(_RainImage,sampler_RainImage,screen+distortion).rgb;
                        float fresnel=.23+.63*pow(1.-saturate(-ray.y),3.);
                        float wet=exp(-2.8*abs(abs(uv.x)-3.68+.29*slope.y));
                        tone=rock*float3(.19,.21,.31)*arm.x*(.8+.36*slope.y);
                        tone=lerp(tone,reflected,_Reflect*fresnel*arm.x*(1.-.35*arm.y));
                        tone+=neon*wet*(.32+.13*slope.x)+float3(.82,.48,.12)*ring;
                        tone+=float3(.12,.19,.24)*max(0.,ripple);
                    }
                    else if(_NightSurface>1.5)
                    {
                        float2 wall=float2(i.world.x+i.world.z,i.world.y)*float2(1.55,1.12);
                        float2 window=step(float2(.43,.56),frac(wall));
                        float lights=step(.77,rainHash(floor(wall)))*window.x*window.y;
                        tone*=.15+.32*i.pigment.a;
                        tone+=lerp(float3(.06,.32,.47),float3(.74,.3,.16),rainHash(floor(wall*.25)))*lights*.42;
                        tone+=float3(.038,.012,.08)*saturate(1.-i.world.y*.04);
                    }
                    else if(_NightSurface>.5)
                    {
                        float2 tex=float2(i.world.x+i.world.z,i.world.y)*.57;
                        float3 brick=SAMPLE_TEXTURE2D(_Albedo,sampler_Albedo,tex).rgb;
                        float2 slope=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,tex).rg*2.-1.;
                        float ao=SAMPLE_TEXTURE2D(_Occlusion,sampler_Occlusion,tex).r;
                        if(i.pigment.r>i.pigment.g*1.2 && i.pigment.a<.1)
                            tone=brick*float3(.53,.26,.31)*ao*(.75+.47*slope.y+.24*slope.x);
                        else tone*=.32+.49*i.pigment.a;
                        tone+=.055*neon*exp(-.78*abs(abs(uv.x)-7.2));
                    }
                    else if(_VertexPigment>.5)
                    {
                        if(i.depth>2. && abs(uv.x)>4. && i.world.y<1.4) tone*=.22;
                        if(i.depth>2. && abs(uv.x)<4. && uv.y>8.) tone*=.52;
                        float3 nrm=normalize(i.normal);
                        float spec=pow(saturate(dot(nrm,normalize(float3(.43,.83,-.33)-ray))),28.);
                        tone+=float3(.91,.72,.4)*spec*.48;
                        tone+=i.pigment.a*float3(.21,.49,.68);
                        tone+=neon*pow(1.-saturate(abs(dot(ray,nrm))),4.)*.15;
                    }
                    if(_NightSurface<3.5)
                        tone=lerp(tone,float3(.042,.023,.104),.85*smoothstep(15.,66.,i.depth));
                    // Scattering in the rain behind the gold silhouette. Integrate
                    // to the visible surface so hands and near petals occlude the glow.
                    float3 toSun=_KangyuanSolarOrigin-GetCameraPositionWS();
                    float along=clamp(dot(toSun,ray),0.,i.depth);
                    float3 d=toSun-ray*along;
                    float haze=exp(-.34*dot(d,d));
                    tone+=float3(.33,.104,.018)*haze*smoothstep(5.,9.,i.depth);
                    tone+=float3(.021,.04,.082)*smoothstep(3.,20.,i.depth);
                    float3 toArc=_StormFlash.xyz-GetCameraPositionWS();
                    float3 gap=toArc-ray*clamp(dot(ray,toArc),0.,i.depth);
                    float3 diff=_StormFlash.xyz-i.world;
                    tone+=_StormFlash.w*(float3(.22,.49,.91)*exp(-dot(diff,diff)*.052)
                          +float3(1.,.57,.18)*exp(-dot(gap,gap)*1.55));
                    if(i.depth>2.)
                    {
                        float2 sky=float2(atan2(ray.x,ray.z),ray.y)*float2(54.,4.);
                        float drops=rain(sky,_Time.y)+.55*rain(sky*1.57+20.,_Time.y*1.2);
                        tone+=float3(.25,.69,.84)*drops*.55;
                    }
                }
                tone+=_Flare*_Color.rgb;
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
                return half4(lerp(tone,float3(.95,.747,.52), smoothstep(17,57,i.depth)*(1.-_VertexPigment)*(1.-_CampusBase.w)),1);
            }
            ENDHLSL
        }
    }
}
