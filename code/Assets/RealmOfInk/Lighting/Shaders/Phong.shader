Shader "RealmOfInk/Phong"
{
    // Self-authored Blinn-Phong reflection model (module 03). Computes ambient,
    // diffuse and specular manually from our own light uniforms; does not use the
    // engine's lighting. _LightDir/_LightColor/_AmbientColor are global shader
    // properties written by PhongLightController. _GOURAUD switches between
    // per-vertex (Gouraud) and per-pixel (Phong shading) evaluation.
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.72, 0.72, 0.75, 1)
        _SpecularColor ("Specular Color", Color) = (1, 1, 1, 1)
        _Shininess ("Shininess", Range(1, 256)) = 48
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile __ _GOURAUD

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Module 05's shared shadow sampling. Safe without a shadow provider:
            // ROI_ShadowVisibility early-returns 1 (fully lit) when
            // _ROI_ShadowValid < 0.5, so LightingLab still renders unchanged.
            #include "../../Shadow/Shaders/ShadowSampling.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                #ifdef _GOURAUD
                float3 vertexLight : TEXCOORD2;
                #endif
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _SpecularColor;
                float _Shininess;
            CBUFFER_END

            // Global light uniforms written by PhongLightController via
            // Shader.SetGlobal*. Shared across materials, so they stay outside
            // UnityPerMaterial.
            float4 _LightDir;     // direction FROM surface TO light
            float4 _LightColor;   // light color (premultiplied intensity)
            float4 _AmbientColor; // ambient term

            // shadow is module 05's visibility factor (1 = lit, 0 = occluded). It
            // scales the DIRECT light only, leaving the ambient term untouched.
            float3 Evaluate(float3 normal, float3 toLight, float3 toView, float shadow)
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

                return _AmbientColor.rgb + _LightColor.rgb * (diffuse + specular) * shadow;
            }

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                #ifdef _GOURAUD
                float3 toView = GetWorldSpaceViewDir(OUT.positionWS);
                float shadow = ROI_ShadowVisibility(OUT.positionWS, OUT.normalWS);
                OUT.vertexLight = Evaluate(OUT.normalWS, _LightDir.xyz, toView, shadow);
                #endif
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                #ifdef _GOURAUD
                return half4(IN.vertexLight, 1);
                #else
                float3 nWS = NormalizeNormalPerPixel(IN.normalWS);
                float3 toView = GetWorldSpaceViewDir(IN.positionWS);
                float shadow = ROI_ShadowVisibility(IN.positionWS, nWS);
                return half4(Evaluate(nWS, _LightDir.xyz, toView, shadow), 1);
                #endif
            }
            ENDHLSL
        }
    }
}
