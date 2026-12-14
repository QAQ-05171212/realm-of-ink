Shader "RealmOfInk/NPR/InkWashBasic"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _PaperTex ("Paper Texture", 2D) = "white" {}
        _PaperScale ("Paper Tiling", Float) = 6.0
        _PaperStrength ("Paper Strength", Range(0, 1)) = 0.28
        _InkDarkColor ("Dark Ink", Color) = (0.09, 0.10, 0.12, 1.0)
        _InkMidColor ("Mid Ink", Color) = (0.35, 0.37, 0.40, 1.0)
        _InkLightColor ("Light Wash", Color) = (0.93, 0.91, 0.87, 1.0)
        _OutlineColor ("Outline Ink Color", Color) = (0.05, 0.05, 0.07, 1.0)
        _OutlinePower ("Outline Power", Range(0.5, 8.0)) = 3.2
        _OutlineStrength ("Outline Strength", Range(0, 1)) = 0.65
        _DepthEdgeThreshold ("Depth Edge Threshold", Range(0.0001, 0.02)) = 0.0025
        _DepthEdgeStrength ("Depth Edge Strength", Range(0, 1)) = 0.45
        _MidThreshold ("Mid Step Threshold", Range(0, 1)) = 0.42
        _LightThreshold ("Light Step Threshold", Range(0, 1)) = 0.80
        _StepSoftness ("Step Softness", Range(0.005, 0.15)) = 0.03
        _InkTransition ("Ink Transition", Range(0, 1)) = 1.0
        _TransitionOrigin ("Transition Origin", Vector) = (0, 0, 0, 0)
        _TransitionRadius ("Transition Radius", Float) = 6.0
        _TransitionFeather ("Transition Feather", Range(0.05, 5.0)) = 1.2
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float4 positionNDC : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_PaperTex);
            SAMPLER(sampler_PaperTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _PaperScale;
                float _PaperStrength;
                half4 _InkDarkColor;
                half4 _InkMidColor;
                half4 _InkLightColor;
                half4 _OutlineColor;
                float _OutlinePower;
                float _OutlineStrength;
                float _DepthEdgeThreshold;
                float _DepthEdgeStrength;
                float _MidThreshold;
                float _LightThreshold;
                float _StepSoftness;
                float _InkTransition;
                float4 _TransitionOrigin;
                float _TransitionRadius;
                float _TransitionFeather;
            CBUFFER_END

            float SampleLinear01DepthSafe(float2 uv)
            {
                float2 clampedUV = saturate(uv);
                float rawDepth = SampleSceneDepth(clampedUV);
                return Linear01Depth(rawDepth, _ZBufferParams);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerPixel(normInputs.normalWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.positionNDC = posInputs.positionNDC;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = GetMainLight();
                float3 nWS = normalize(IN.normalWS);
                float3 lWS = normalize(mainLight.direction);
                float3 vWS = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // 1. 三段式水墨明暗阶跃
                float ndotl = saturate(dot(nWS, lWS)) * 0.5 + 0.5;
                float soft = max(_StepSoftness, 0.002);
                float midMask = smoothstep(_MidThreshold - soft, _MidThreshold + soft, ndotl);
                float lightMask = smoothstep(_LightThreshold - soft, _LightThreshold + soft, ndotl);

                half3 inkColor = lerp(_InkDarkColor.rgb, _InkMidColor.rgb, (half)midMask);
                inkColor = lerp(inkColor, _InkLightColor.rgb, (half)lightMask);

                // 2. 视角边缘轮廓 + 深度跳变辅助轮廓
                float rimRaw = pow(1.0 - saturate(dot(nWS, vWS)), _OutlinePower);
                float rimMask = smoothstep(0.15, 0.85, rimRaw) * _OutlineStrength;

                float2 screenUV = IN.positionNDC.xy / max(IN.positionNDC.w, 1e-5);
                float2 texel = _ScreenParams.zw - 1.0;
                float dC = SampleLinear01DepthSafe(screenUV);
                float dL = SampleLinear01DepthSafe(screenUV + float2(-texel.x, 0.0));
                float dR = SampleLinear01DepthSafe(screenUV + float2(texel.x, 0.0));
                float dU = SampleLinear01DepthSafe(screenUV + float2(0.0, texel.y));
                float dD = SampleLinear01DepthSafe(screenUV + float2(0.0, -texel.y));
                float depthDiff = max(max(abs(dC - dL), abs(dC - dR)), max(abs(dC - dU), abs(dC - dD)));
                float depthEdge = smoothstep(_DepthEdgeThreshold * 0.5, _DepthEdgeThreshold * 2.0, depthDiff) * _DepthEdgeStrength;

                float edgeMask = saturate(max(rimMask, depthEdge));
                inkColor = lerp(inkColor, _OutlineColor.rgb, (half)edgeMask);

                // 3. 宣纸纹理与基础底图叠加
                half3 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                half3 paperTex = SAMPLE_TEXTURE2D(_PaperTex, sampler_PaperTex, IN.uv * _PaperScale).rgb;
                half3 paperModulated = inkColor * lerp(1.0h, paperTex, (half)_PaperStrength);

                // 4. 基于 _TransitionOrigin 的空间扩散过渡
                float distToOrigin = distance(IN.positionWS, _TransitionOrigin.xyz);
                float maxRadius = max(_TransitionRadius, 0.01);
                float feather = max(_TransitionFeather, 0.01);
                float waveFront = _InkTransition * (maxRadius + feather);
                float spatialMask = 1.0 - smoothstep(waveFront - feather, waveFront, distToOrigin);
                float blendFactor = saturate(lerp(_InkTransition, spatialMask, 0.5));

                half3 finalRgb = lerp(baseTex, paperModulated, (half)blendFactor);
                return half4(finalRgb, 1.0h);
            }
            ENDHLSL
        }
    }
}