#ifndef ROI_CUSTOM_SHADOW_INCLUDED
#define ROI_CUSTOM_SHADOW_INCLUDED
// Include after URP Core.hlsl. Return 1=lit, 0=occluded. Multiply DIRECT light only.
TEXTURE2D(_ROI_ShadowDepth);
SAMPLER(sampler_ROI_ShadowDepth);
float4x4 _ROI_WorldToShadowTexture;
float4 _ROI_ShadowTexelSize;
float4 _ROI_ShadowSettings; // constant bias, slope bias, PCF radius 0/1/2, bypass sampling
float4 _ROI_ShadowLightDirection, _ROI_ShadowLightColor;
float _ROI_ShadowValid;

float ROI_ShadowVisibility(float3 positionWS, float3 normalWS)
{
    if (_ROI_ShadowValid < .5 || _ROI_ShadowSettings.w > .5) return 1;
    float4 h = mul(_ROI_WorldToShadowTexture, float4(positionWS, 1));
    if (h.w <= 0) return 1;
    float3 p = h.xyz / h.w;
    if (any(p < 0) || any(p > 1)) return 1;
    float3 n = normalWS * rsqrt(max(dot(normalWS, normalWS), 1e-12));
    float bias = _ROI_ShadowSettings.x + _ROI_ShadowSettings.y *
        (1 - saturate(dot(n, _ROI_ShadowLightDirection.xyz)));
    int radius = (int)_ROI_ShadowSettings.z;
    float lit = 0, count = 0;
    [loop] for (int y = -radius; y <= radius; ++y)
    [loop] for (int x = -radius; x <= radius; ++x)
    {
        float2 uv = p.xy + float2(x, y) * _ROI_ShadowTexelSize.xy;
        // Out-of-map taps are lit, never a clamped dark streak.
        float d = SAMPLE_TEXTURE2D_LOD(_ROI_ShadowDepth, sampler_ROI_ShadowDepth, uv, 0).r;
        lit += (any(uv < 0) || any(uv > 1) || p.z - bias <= d) ? 1 : 0;
        count += 1;
    }
    return lit / count;
}

// 03 passes its own linear lighting terms. With Gouraud, interpolate the direct
// term first and still compare depth per fragment to preserve shadow edges.
float3 ROI_ApplyShadow(float3 positionWS, float3 normalWS, float3 ambient, float3 direct)
{
    return ambient + ROI_ShadowVisibility(positionWS, normalWS) * direct;
}
#endif
