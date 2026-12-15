\# 水墨渲染（NPR）



负责项目的水墨非真实感渲染（Non-Photorealistic Rendering，NPR）表现，包括三段式明暗分层墨色、视角与深度双轮廓描边、宣纸纹理叠加，以及基于空间波前的现实世界与水墨世界过渡效果。



模块通过实现 `IWorldVisual` 接收逻辑层的世界切换状态，并通过 URP Renderer Feature 接入渲染管线，实现水墨效果的渲染与合成。



\---



\## 目录结构



\- \*\*`Shaders/`\*\*：核心着色器 `InkWashBasic.shader`（`RealmOfInk/NPR/InkWashBasic`），负责物体表面的水墨明暗分层、轮廓描边、宣纸纹理及世界过渡效果。

\- \*\*`Materials/`\*\*：水墨材质 `InkWash.mat` 和合成材质 `InkComposite.mat`，分别用于配置水墨表面参数与合成效果。

\- \*\*`Textures/`\*\*：宣纸底纹等水墨材质贴图资源。

\- \*\*`Rendering/`\*\*：URP 自定义渲染管线扩展，包括：

&#x20; - `InkRenderFeature.cs`：自定义 Renderer Feature，负责将水墨渲染功能接入 URP。

&#x20; - `InkRenderPass.cs`：自定义渲染 Pass，负责执行水墨渲染与合成处理。

&#x20; - `InkRenderSettings.cs`：渲染设置，用于管理相关渲染参数。

&#x20; - `InkComposite.shader`：水墨合成着色器。

\- \*\*`Scripts/`\*\*：`InkWorldVisual.cs` 等视觉过渡驱动组件，负责接收世界切换状态并同步更新水墨材质参数。

\- \*\*`Scenes/`\*\*：主场景 `MainGame.unity`，用于与项目其他模块进行联调。



\---



\## 核心渲染实现



\### 1. 三段式水墨明暗分层



通过主光源漫反射计算物体表面的基础明暗值，并结合自定义阴影可见性函数 `ROI\_ShadowVisibility`，获得最终的明暗权重。



利用 `\_MidThreshold`、`\_LightThreshold` 和 `\_StepSoftness` 将明暗划分为深墨、中墨与浅洗三个层次，分别对应 `\_InkDarkColor`、`\_InkMidColor` 和 `\_InkLightColor`，形成具有水墨画风格的阶梯式明暗表现。



\### 2. 双重边缘轮廓



\- \*\*视角菲涅尔轮廓\*\*：根据表面法线与观察方向的夹角计算边缘权重，通过 `\_OutlinePower` 和 `\_OutlineStrength` 控制轮廓的范围与强度。

\- \*\*屏幕深度轮廓\*\*：采样屏幕空间邻域深度信息，检测物体边缘及结构交界处的深度变化，并通过 `\_DepthEdgeThreshold` 和 `\_DepthEdgeStrength` 控制描边效果。



两种轮廓方式相结合，使物体外轮廓和内部结构边界都具有水墨线条表现。



\### 3. 宣纸纹理调制



通过 `\_PaperTex` 采样宣纸纹理，利用 `\_PaperScale` 控制纹理平铺比例，并通过 `\_PaperStrength` 调节纸面纤维对水墨颜色的影响，使最终画面呈现宣纸质感。



\### 4. 空间波前世界过渡



根据 `\_TransitionOrigin`、`\_InkTransition`、`\_TransitionRadius` 和 `\_TransitionFeather` 计算空间扩散波前遮罩。



通过空间距离与过渡进度共同控制水墨效果的覆盖范围，使现实世界能够逐渐转变为水墨世界，并在反向切换时恢复原始 Lit 外观。



\### 5. URP 自定义渲染与合成



通过 `InkRenderFeature` 将自定义水墨渲染 Pass 接入 URP Renderer，利用 `InkRenderPass` 执行对应的渲染处理，并通过 `InkComposite.shader` 和 `InkComposite.mat` 完成水墨合成。



相关渲染参数由 `InkRenderSettings` 统一管理，形成独立的 NPR 渲染管线扩展。



\---



\## 对外接口与材质参数



\### 接口实现



\- \*\*`IWorldVisual`\*\*：由 `InkWorldVisual` 实现，接收逻辑层传入的 `WorldTransition`，根据 `From`、`Target`、`Progress` 和 `Origin` 同步更新水墨材质的过渡进度与空间扩散中心。

\- \*\*URP Renderer Feature\*\*：通过 `InkRenderFeature` 接入自定义渲染流程，并由 `InkRenderPass` 执行对应的渲染处理。

\- \*\*`InkRenderSettings`\*\*：管理 NPR 渲染所需的相关设置。



\### 关键 Shader 属性



| 属性名 | 说明 |

| :--- | :--- |

| `\_InkDarkColor` / `\_InkMidColor` / `\_InkLightColor` | 深墨、中墨、浅洗三阶基础墨色 |

| `\_MidThreshold` / `\_LightThreshold` / `\_StepSoftness` | 明暗阶跃阈值与过渡带宽 |

| `\_DarkInkWeightScale` | 深墨档权重缩放系数 |

| `\_OutlineColor` / `\_OutlinePower` / `\_OutlineStrength` | 轮廓墨色、菲涅尔幂次与轮廓强度 |

| `\_DepthEdgeThreshold` / `\_DepthEdgeStrength` | 深度边缘检测阈值与混合强度 |

| `\_PaperTex` / `\_PaperScale` / `\_PaperStrength` | 宣纸纹理贴图、平铺缩放与混合强度 |

| `\_ShadowStrength` | 自定义阴影可见性对明暗阶跃的影响权重 |

| `\_InkTransition` / `\_TransitionOrigin` / `\_TransitionRadius` / `\_TransitionFeather` | 世界过渡进度、波前原点、扩散半径与边缘羽化宽度 |



\---



\## 集成与验证



\- \*\*水墨效果验证\*\*：检查场景物体的三段式墨色、轮廓描边及宣纸纹理表现。

\- \*\*渲染管线验证\*\*：确认 `InkRenderFeature` 已正确配置到 URP Renderer，并能够正常执行水墨渲染与合成。

\- \*\*主场景联调\*\*：在 `MainGame.unity` 中进入 Play 模式，交互激活印章后按 `R` 键切换现实世界与水墨世界。

\- \*\*过渡效果验证\*\*：检查进入水墨世界时空间波前能否正常扩散，以及退出水墨世界时能否平滑恢复原始 Lit 外观。

\- \*\*连续切换验证\*\*：多次切换现实与水墨世界，确认渲染状态及过渡效果正常。

