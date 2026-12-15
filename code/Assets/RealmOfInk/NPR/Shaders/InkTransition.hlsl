#ifndef ROI_INK_TRANSITION_INCLUDED
#define ROI_INK_TRANSITION_INCLUDED
float2 ROI_DepthTexel(float2 dimensions)
{
    return rcp(max(dimensions, float2(1.0, 1.0)));
}
float ROI_InkMask(float progress, float distanceToOrigin, float radius, float feather)
{
    float p = saturate(progress);
    if (p <= 0.0) return 0.0;
    if (p >= 1.0) return 1.0;
    float edge = max(feather, 0.01);
    float front = p * (max(radius, 0.01) + edge);
    return 1.0 - smoothstep(front - edge, front, distanceToOrigin);
}
float4 ROI_InkComposite(float4 reality, float4 ink)
{
    return float4(lerp(reality.rgb, ink.rgb, saturate(ink.a)), reality.a);
}
#endif
