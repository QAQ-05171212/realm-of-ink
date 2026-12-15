# 光照着色

自主 Phong 光照、Gouraud 与 Phong shading、材质和光源参数。独立实验场景使用 LightingLab。

## 阴影联动（与 05 联合，C09）

`Phong.shader` 直接 include 05 的 `Shadow/Shaders/ShadowSampling.hlsl`，在片段（Phong）与顶点（Gouraud）中调用 `ROI_ShadowVisibility(positionWS, normalWS)` 采样 05 生成的 `_ROI_ShadowDepth` 阴影贴图，并把可见度因子只乘到直接光（ambient 保持不变）。无阴影 provider 时 `_ROI_ShadowValid < 0.5`，函数早退返回 1（全亮），因此 LightingLab 单独运行时表现不变。

联合验证场景 `LightingShadowLab`（`LightingShadowLabBuilder`）同时放置 03 的 Phong 材质物体与 05 的 `CustomShadowMap`，两个光方向取自同一方向光以保证阴影区域与实际受光一致。证据截图见 `demo/lighting/`：`shadow_phong.png`（逐像素，阴影开）、`shadow_off.png`（阴影关）、`shadow_gouraud.png`（逐顶点）。
