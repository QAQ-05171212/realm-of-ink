Shader "RealmOfInk/NPR/InkWashBasic"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _PaperTex ("Paper Texture", 2D) = "white" {}
        _PaperScale ("Paper Tiling", Float) = 6.0
        _PaperStrength ("Paper Strength", Range(0, 1)) = 0.35
        _InkDarkColor ("Dark Ink", Color) = (0.06, 0.07, 0.09, 1.0)
        _InkMidColor ("Mid Ink", Color) = (0.28, 0.30, 0.34, 1.0)
        _InkLightColor ("Light Wash", Color) = (0.82, 0.80, 0.75, 1.0)
        _DarkInkWeightScale ("Dark Ink Weight", Range(0, 2)) = 1.0
        _OutlineColor ("Outline Ink Color", Color) = (0.05, 0.05, 0.07, 1.0)
        _OutlinePower ("Outline Power", Range(0.5, 8.0)) = 3.2
        _OutlineStrength ("Outline Strength", Range(0, 1)) = 0.70
        _DepthEdgeThreshold ("Depth Edge Threshold", Range(0.0001, 0.02)) = 0.0025
        _DepthEdgeStrength ("Depth Edge Strength", Range(0, 1)) = 0.45
        _MidThreshold ("Mid Step Threshold", Range(0, 1)) = 0.52
        _LightThreshold ("Light Step Threshold", Range(0, 1)) = 0.82
        _StepSoftness ("Step Softness", Range(0.005, 0.15)) = 0.03
        _ShadowStrength ("Custom Shadow Strength", Range(0, 1)) = 1.0
        _InkTransition ("Ink Transition", Range(0, 1)) = 1.0
        _TransitionOrigin ("Transition Origin", Vector) = (0, 0, 0, 0)
        _TransitionRadius ("Transition Radius", Float) = 14.0
        _TransitionFeather ("Transition Feather", Range(0.05, 5.0)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../../Shadow/Shaders/ShadowSampling.hlsl"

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
                float _DarkInkWeightScale;
                half4 _OutlineColor;
                float _OutlinePower;
                float _OutlineStrength;
                float _DepthEdgeThreshold;
                float _DepthEdgeStrength;
                float _MidThreshold;
                float _LightThreshold;
                float _StepSoftness;
                float _ShadowStrength;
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

                // 0. 采样自定义阴影贴图可见性（直接光与阴影综合明暗值）
                float rawShadow = ROI_ShadowVisibility(IN.positionWS, nWS);
                float shadowVis = lerp(1.0, rawShadow, saturate(_ShadowStrength));

                // 1. 归一化明暗值 [0, 1] 与三段式水墨权重（深墨 / 中墨 / 浅洗）
                // 使用直接漫反射与阴影叠加，保证背光区与阴影区能稳定落入深墨档
                float ndotlDirect = saturate(dot(nWS, lWS));
                float shadeValue = saturate(ndotlDirect * shadowVis);

                float soft = max(_StepSoftness, 0.005);
                float midEnd = max(_MidThreshold, soft * 2.0);
                float lightStart = max(_LightThreshold, midEnd + soft * 2.0);

                // 深墨档权重：暗部/阴影区权重高，随明暗值升高平滑过渡到中墨
                float darkRaw = 1.0 - smoothstep(midEnd - soft, midEnd + soft, shadeValue);
                float darkWeight = saturate(darkRaw * _DarkInkWeightScale);

                // 浅洗档权重：高明暗区进入浅洗
                float lightWeight = smoothstep(lightStart - soft, lightStart + soft, shadeValue);

                // 中墨档权重：剩余区间权重
                float midWeight = saturate(1.0 - max(darkWeight, lightWeight));
                float weightSum = max(darkWeight + midWeight + lightWeight, 1e-4);
                darkWeight /= weightSum;
                midWeight /= weightSum;
                lightWeight /= weightSum;

                half3 inkColor =
                    _InkDarkColor.rgb * (half)darkWeight +
                    _InkMidColor.rgb * (half)midWeight +
                    _InkLightColor.rgb * (half)lightWeight;

                // 2. 视角边缘轮廓 + 深度跳变辅助轮廓
                float rimRaw = pow(1.0 - saturate(dot(nWS, vWS)), _OutlinePower);
                float rimMask = smoothstep(0.15, 0.85, rimRaw) * _OutlineStrength;

                float2 screenUV = IN.positionNDC.xy / max(IN.positionNDC.w, 1e-5);
                float2 texel = _ScreenParams.zw;
                float dC = SampleLinear01DepthSafe(screenUV);
                float dL = SampleLinear01DepthSafe(screenUV + float2(-texel.x, 0.0));
                float dR = SampleLinear01DepthSafe(screenUV + float2(texel.x, 0.0));
                float dU = SampleLinear01DepthSafe(screenUV + float2(0.0, texel.y));
                float dD = SampleLinear01DepthSafe(screenUV + float2(0.0, -texel.y));
                float depthDiff = max(max(abs(dC - dL), abs(dC - dR)), max(abs(dC - dU), abs(dC - dD)));
                float depthEdge = smoothstep(_DepthEdgeThreshold * 0.5, _DepthEdgeThreshold * 2.0, depthDiff) * _DepthEdgeStrength;

                float edgeMask = saturate(max(rimMask, depthEdge));
                inkColor = lerp(inkColor, _OutlineColor.rgb, (half)edgeMask);

                // 3. 宣纸纹理叠加（若未赋贴图则保持柔和宣纸明暗，避免纯白）
                half3 paperTex = SAMPLE_TEXTURE2D(_PaperTex, sampler_PaperTex, IN.uv * _PaperScale).rgb;
                half3 paperFactor = lerp(1.0h, saturate(paperTex), (half)_PaperStrength);
                half3 inkWithPaper = inkColor * paperFactor;

                // 4. 基于 _TransitionOrigin 的空间扩散过渡
                float distToOrigin = distance(IN.positionWS, _TransitionOrigin.xyz);
                float maxRadius = max(_TransitionRadius, 0.01);
                float feather = max(_TransitionFeather, 0.01);
                float waveFront = _InkTransition * (maxRadius + feather);
                float spatialMask = 1.0 - smoothstep(waveFront - feather, waveFront, distToOrigin);

                // 过渡进度与空间波前结合，保证即使 _InkTransition 较低也能体现水墨层次
                float transitionMask = saturate(max(_InkTransition * 0.65, spatialMask * _InkTransition));

                half3 finalRgb = lerp(inkColor, inkWithPaper, saturate((half)_InkTransition));
                finalRgb = lerp(finalRgb, inkWithPaper, (half)transitionMask);
                return half4(finalRgb, 1.0h);
            }
            ENDHLSL
        }
    }
}