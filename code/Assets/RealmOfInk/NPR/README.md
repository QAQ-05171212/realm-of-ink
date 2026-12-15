\# 水墨渲染（NPR）



负责项目的水墨非真实感渲染表现，包括三段式明暗分层墨色、视角与深度双轮廓描边、宣纸纹理叠加以及基于空间波前的世界过渡效果。模块通过实现 `IWorldVisual` 接收逻辑层的世界切换状态，并接入 `IDebugModule` 提供运行时参数调节能力。



\---



\## 目录结构



\* \*\*`Shaders/`\*\*：核心着色器 `InkWashBasic.shader`（`RealmOfInk/NPR/InkWashBasic`），基于 URP `UniversalForward` 实现水墨着色与自定义阴影采样集成\[cite: 6]。

\* \*\*`Materials/`\*\*：标准水墨材质 `InkWash.mat`，配置基准墨色、阶跃阈值、轮廓及宣纸参数\[cite: 7]。

\* \*\*`Textures/`\*\*：宣纸底纹等水墨材质贴图资源\[cite: 2]。

\* \*\*`Scripts/`\*\*：

&#x20; \* `IWorldVisual` 相关视觉过渡驱动组件（接收 `WorldTransition` 并更新材质过渡属性）\[cite: 6, 9]。

&#x20; \* `NprDebugModule.cs`：实现 `IDebugModule` 的运行时 `OnGUI` 参数调试面板\[cite: 8]。

\* \*\*`Scenes/`\*\*：模块独立测试场景 `InkLab`（主场景联调集成于 `Scenes/MainGame.unity`）\[cite: 9]。



\---



\## 核心渲染实现（`InkWashBasic.shader`）



1\. \*\*三段式水墨明暗分层\*\*

&#x20;  \* 采样主光源直接漫反射 `dot(nWS, lWS)` 并结合自定义阴影贴图可见性 `ROI\_ShadowVisibility`（受 `\_ShadowStrength` 控制），得到归一化明暗值\[cite: 6]。

&#x20;  \* 以 `\_MidThreshold` 与 `\_LightThreshold`（配合柔化带宽 `\_StepSoftness`）划分并归一化深墨（`\_InkDarkColor`）、中墨（`\_InkMidColor`）与浅洗（`\_InkLightColor`）三段权重，确保暗部与阴影区呈现层次分明的墨色过渡\[cite: 6]。

2\. \*\*双重边缘轮廓\*\*

&#x20;  \* \*\*视角菲涅尔轮廓\*\*：基于 `pow(1.0 - dot(nWS, vWS), \_OutlinePower)` 提取物体边缘轮廓，由 `\_OutlineStrength` 控制混合强度\[cite: 6]。

&#x20;  \* \*\*屏幕深度跳变轮廓\*\*：采样屏幕空间四邻域线性深度（步长 `\_ScreenParams.zw`），当深度差超过 `\_DepthEdgeThreshold` 时补强结构交界线\[cite: 6]。

3\. \*\*宣纸纹理调制\*\*

&#x20;  \* 按 `\_PaperScale` 平铺采样 `\_PaperTex`，通过 `\_PaperStrength` 将纸面纤维明暗调制到水墨基底上\[cite: 6]。

4\. \*\*空间扩散世界过渡\*\*

&#x20;  \* 根据 `\_TransitionOrigin`、`Progress`（`\_InkTransition`）、`\_TransitionRadius` 与 `\_TransitionFeather` 计算由过渡原点向外扩散的波前遮罩，驱动现实与水墨状态之间的平滑切换\[cite: 6]。



\---



\## 对外接口与材质参数契约



\### 接口实现

\* \*\*`IWorldVisual`\*\*：接收逻辑层传入的 `WorldTransition`（`From`、`Target`、`Progress`、`Origin`），同步驱动场景水墨材质的过渡进度与扩散中心点\[cite: 6, 9]。

\* \*\*`IDebugModule`（`NprDebugModule`）\*\*：

&#x20; \* 模块标识：`Id = "npr.debug"`，`DisplayName = "04 NPR 水墨调试"`\[cite: 8]。

&#x20; \* 通过 `SetVisible(bool)` 控制调试面板显隐，支持运行时实时调节 `\_InkTransition`、`\_ShadowStrength`、`\_OutlineStrength` 与 `\_PaperStrength`\[cite: 8]。



\### 关键 Shader 属性

| 属性名 | 说明 |

| :--- | :--- |

| `\_InkDarkColor` / `\_InkMidColor` / `\_InkLightColor` | 深墨、中墨、浅洗三阶基础墨色\[cite: 6] |

| `\_MidThreshold` / `\_LightThreshold` / `\_StepSoftness` | 深-中、中-浅明暗阶跃阈值与过渡带宽\[cite: 6] |

| `\_DarkInkWeightScale` | 深墨档权重缩放系数\[cite: 6] |

| `\_OutlineColor` / `\_OutlinePower` / `\_OutlineStrength` | 轮廓墨色、菲涅尔幂次与轮廓总强度\[cite: 6] |

| `\_DepthEdgeThreshold` / `\_DepthEdgeStrength` | 深度边缘检测阈值与混合强度\[cite: 6] |

| `\_PaperTex` / `\_PaperScale` / `\_PaperStrength` | 宣纸纹理贴图、平铺缩放与混合强度\[cite: 6] |

| `\_ShadowStrength` | 自定义阴影可见性对明暗阶跃的影响权重\[cite: 6] |

| `\_InkTransition` / `\_TransitionOrigin` / `\_TransitionRadius` / `\_TransitionFeather` | 世界过渡进度、波前原点、最大扩散半径与边缘羽化宽度\[cite: 6] |



\---



\## 集成与验证



\* \*\*独立调试\*\*：在 `InkLab` 场景中直接调整 `InkWash.mat` 或通过 `NprDebugModule` 测试单模块渲染表现\[cite: 8, 9]。

\* \*\*主场景联调\*\*：在 `MainGame.unity` 中进入 Play 模式，交互激活印章后按 `R` 键切换现实/水墨世界，验证分层墨色、边缘轮廓、自定义阴影与空间扩散过渡表现\[cite: 9]。

