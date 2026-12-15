# 水墨渲染（NPR）

模块提供三段式墨色、视角与深度描边、宣纸纹理和空间波前过渡，通过 `IWorldVisual` 接收关卡的世界状态，使用 URP RenderGraph 叠加水墨画面。

## 工程接入

使用 Unity 6000.0.65f1、URP 17.0.4 打开 `code`。主场景为 `Assets/RealmOfInk/Scenes/MainGame.unity`，独立样例为本模块的 `Scenes/InkLab.unity`。

- `Settings/RealmRenderer.asset` 已配置 `InkRenderFeature`，引用 `NPR/InkRenderSettings.asset`。
- `InkRenderSettings` 指定水墨材质、合成材质与 `InkWorld` 层。MainGame 的原表面材质继续承担现实画面，水墨渲染使用运行时克隆材质。
- `InkWorldVisual` 同步过渡进度和原点，兼容 InkLab 原有的 `targetMaterials`。MainGame 的驱动引用指向该组件。
- CombatJourney 加载的校园模型加入 `InkWorld` 层。角色、桥梁和战斗实体仍按各自模块控制。

## 渲染过程

`InkWashBasic.shader` 根据主光方向与 05 的 `ROI_ShadowVisibility` 计算深墨、中墨和浅洗权重，再叠加视角轮廓、屏幕深度轮廓及宣纸纹理。深度邻域使用缩放后画面尺寸的倒数，采样距离为一个像素。

`InkTransition.hlsl` 统一计算空间遮罩。进度 0 保留现实画面，进度 1 完整覆盖所选物体，中间进度根据原点距离、半径与羽化宽度传播；反向切换使用相反的进度。默认扩散半径为 32。

`InkRenderPass` 在不透明物体之后，以原深度只读方式绘制所选物体。水墨纹理使用 RGBA8 保存颜色与覆盖率，避免相机 HDR 格式丢失 alpha。合成阶段显式读取相机颜色和 RenderGraph 管理的全局水墨纹理，按覆盖率混合，并保留现实画面的 alpha。进度 0 跳过额外绘制；结束时释放运行时材质。

当前工程使用 MSAA 1 和中间颜色纹理。合成采用 Core 的 `Blit.hlsl` 全屏顶点入口。

## 接口与参数

| 入口 | 用途 |
|---|---|
| `InkWorldVisual.SetTransition` | 接收 From、Target、Progress、Origin |
| `InkRenderSettings` | 管理覆盖层、材质、扩散半径和羽化 |
| `NprDebugModule` | 通过 `IDebugModule` 调整墨色、描边、宣纸与过渡 |
| `_InkDarkColor / _InkMidColor / _InkLightColor` | 三档墨色 |
| `_MidThreshold / _LightThreshold / _StepSoftness` | 明暗分段 |
| `_OutlineStrength / _DepthEdgeStrength` | 两类轮廓强度 |
| `_PaperTex / _PaperScale / _PaperStrength` | 宣纸采样 |
| `_InkTransition / _TransitionOrigin / _TransitionRadius / _TransitionFeather` | 空间扩散 |

## 验证

`Tests/NprIntegrationTests.cs` 提供三项 Unity EditMode 检查，覆盖双向过渡与旧材质接口、合成纹理归属及 MainGame 的现实表面材质。运行 MainGame 时，激活印章后按 R 切换世界，检查 0、中间态和 1 的画面，并重复往返。03/05 的光照与阴影联调在相同场景另行复核。

生产 HLSL 中的过渡、混合及像素步长函数已完成 18 项 Chrome / SwiftShader GPU 读回检查，并通过四组独立 D3DCompile 编译；NPR 状态组件使用 Unity 托管程序集独立编译通过。新增的 Unity 测试及 RenderGraph 场景运行结果在 [项目验证记录](../../../../docs/VERIFICATION.md) 分别记录。

```powershell
python tools/test_npr_math.py --browser 'C:/Program Files/Google/Chrome/Application/chrome.exe'
```

从仓库根目录运行，结果输出到 `artifacts/npr/math-results.json`。该检查将生产 HLSL 纯函数转换为 GLSL 后执行 GPU 读回，覆盖过渡端点、空间波前、双画面混合、alpha 保留和分辨率换算。
