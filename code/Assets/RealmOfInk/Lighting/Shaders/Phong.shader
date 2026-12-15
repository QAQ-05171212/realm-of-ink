Shader "RealmOfInk/Phong"
{
    // Self-authored Blinn-Phong reflection model (module 03). Computes ambient,
    // diffuse and specular manually; does not use the engine's lighting.
    // _LightDir/_LightColor/_AmbientColor are global shader properties written by
    // PhongLightController. _GOURAUD switches between per-vertex (Gouraud) and
    // per-pixel (Phong shading) evaluation.
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.72, 0.72, 0.75, 1)
        _SpecularColor ("Specular Color", Color) = (1, 1, 1, 1)
        _Shininess ("Shininess", Range(1, 256)) = 48
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile __ _GOURAUD
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                #ifdef _GOURAUD
                float3 vertexLight : TEXCOORD2;
                #endif
            };

            float4 _BaseColor;
            float4 _SpecularColor;
            float _Shininess;
            float4 _LightDir;     // global: direction FROM surface TO light
            float4 _LightColor;   // global: light color (premultiplied intensity)
            float4 _AmbientColor; // global: ambient term

            float3 Evaluate(float3 normal, float3 toLight, float3 toView)
            {
                float3 n = normalize(normal);
                float3 l = normalize(toLight);
                float3 v = normalize(toView);

                float ndotl = max(0, dot(n, l));
                float3 diffuse = _BaseColor.rgb * ndotl;

                float3 h = normalize(l + v); // Blinn-Phong half vector
                // Gate the highlight on N·L > 0 so the unlit back side shows no
                // specular term (matches PhongMath.cs).
                float ndoth = ndotl > 0 ? max(0, dot(n, h)) : 0;
                float3 specular = _SpecularColor.rgb * pow(ndoth, _Shininess);

                return _AmbientColor.rgb + _LightColor.rgb * (diffuse + specular);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                #ifdef _GOURAUD
                float3 toView = normalize(_WorldSpaceCameraPos - o.worldPos);
                o.vertexLight = Evaluate(o.worldNormal, _LightDir.xyz, toView);
                #endif
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                #ifdef _GOURAUD
                return fixed4(i.vertexLight, 1);
                #else
                float3 toView = normalize(_WorldSpaceCameraPos - i.worldPos);
                return fixed4(Evaluate(i.worldNormal, _LightDir.xyz, toView), 1);
                #endif
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
