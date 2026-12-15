# 05 实时阴影与光照联调

12/15 提供自主深度生成、采样、联合场景生成器和运行时遮挡物注册。单方向光，固定正交范围，支持不透明网格和 RFloat 渲染纹理。05 的验证材质用于对照，03 负责最终光照材质。

## 03 在同一接收面调试

1. 在 03 的 URP Shader 中使用 `#pragma target 3.5` 或更高版本，先包含 `Core.hlsl`，再包含下方文件。传入世界坐标与世界法线，光照分量用线性颜色。示例中的 `diffuse`、`specular` 已包含光色、强度和材质系数。

   ```hlsl
   #include "Assets/RealmOfInk/Shadow/Shaders/ShadowSampling.hlsl"
   // 在片元函数中调用
   float3 color = ROI_ApplyShadow(positionWS, normalWS, ambient, diffuse + specular);
   ```

2. 按课件 06 将环境光与直接光分开。Gouraud 先插值顶点直接光，Phong 在片元算直接光，两者均在片元采样阴影。已有合成函数可单独调用 `ROI_ShadowVisibility(positionWS, normalWS)`，返回 1 表示受光，0 表示遮挡。两种接法选一种，避免重复相乘。
3. 从 Project 选中已接入的材质，执行 **Realm of Ink → 05 → Create Missing ShadowComparisonLab**。打开 `Assets/RealmOfInk/Scenes/ShadowComparisonLab.unity`，在 Play 模式勾选 **03 / Use comparison material**。未选材质也可生成，之后将材质拖到 Custom shadow provider 的 **Comparison Material**。已有场景保留原样；03 的 `LightingShadowLab` 继续使用其原有入口。
4. 同一盏灯的表面指向光源方向为 `_ROI_ShadowLightDirection.xyz`，光色乘强度为 `_ROI_ShadowLightColor.rgb`。可直接使用这两项。若由 03 驱动，取消 **05 controls light direction**，让 03 在渲染前同步场景方向光，使 `-map.Source.transform.forward` 与 03 的向光向量一致。避免两套脚本同时旋转灯。
5. 先停止光源与遮挡物运动，切换 **Apply shadows to direct light**。关闭后阴影消失，环境光、材质、灯与深度图保持不变。再分别移动光源和遮挡物，切换两种材质检查阴影位置，调整 Bias 观察自阴影和偏移。未加载 03 材质时只能验证 05。

## 01 接入 MainGame

场景只启用一个 `CustomShadowMap`。在 Inspector 绑定方向光、视体中心、不透明遮挡物和 `Shaders/ShadowDepth.shader`，或由引用 `RealmOfInk.Shadow` 的代码调用以下接口。直接引用深度 Shader 以免打包时丢失。主场景无需挂实验室控件。

```csharp
map.Configure(sun, focus, initialRenderers, depthShader); // 初始化，替换整组遮挡物
map.RegisterCaster(spawnedRenderer);                     // 生成时注册，不重复添加
map.UnregisterCaster(spawnedRenderer);                   // 回收时注销
```

在 Update 或 LateUpdate 完成变换与注册。05 在首个有效相机的 `beginCameraRendering` 写入深度图和全局参数，随后接收材质采样。C# 可通过 `IShadowProvider.TryGetFrame(out ShadowFrame frame)` 读取最近一次提交，Update 中可能读到上一帧。返回 false 时忽略输出。无效或越界采样默认受光。

## 深度约定

- `ShadowMath.cs`：按观察基向量、点积与正交视体构造 V/P，再映射到纹理坐标。
- `CustomShadowMap.cs`、`Shaders/ShadowDepth.shader`：注册遮挡物，以独立 CommandBuffer / Shader 写入 RFloat 深度纹理，使用硬件深度附件选最近表面，不读取引擎阴影结果。
- `Shaders/ShadowSampling.hlsl`：世界到光源纹理的齐次转换，执行 `receiver - bias <= stored`；近 0 远 1，视体外默认受光。
- `ShadowLabControls.cs`、`Shaders/DepthPreview.shader`：独立控件和 F8 深度图预览。
- `ShadowFrame.WorldToShadowTexture` 乘世界坐标并除以 w 后得到左下原点的 UV 和归一化深度。无需再翻转 Y 或 Z。默认常量 Bias 为 0.001，斜率 Bias 为 0.0015。手动核对时先将斜率和 PCF 半径均设为 0。

课件依据：04 的视图基变换与正交投影、08 的 Z-buffer。项目要求的 Shadow Mapping 是在这些基础上的两遍可见性扩展。按课件正交矩阵的近面 +1 / 远面 -1 约定，当前纹理深度对应 `(1-z_course)/2`；GPU 光栅化另用 `GL.GetGPUProjectionMatrix(P,true)` 适配，Unity 平台结果仍待实测。课件原件不随代码上传。

## Unity 运行

1. 用 Unity 6000.0.65f1 打开 `code/`，导入 URP 17.0.4。
2. 执行 **Realm of Ink → 05 → Create Missing ShadowLab**。
3. 打开生成的 `Assets/RealmOfInk/Scenes/ShadowLab.unity` 并 Play；F8 显示深度图。
4. Test Runner 运行 `RealmOfInk.Shadow.EditMode` 和 `RealmOfInk.Shadow.PlayMode`。GPU 测试需要图形设备。当前这些 Unity 测试均未运行。

生成器保留已有场景。批处理入口为 `RealmOfInk.Shadow.Editor.ShadowLabBuilder.CreateMissing` 和 `CreateJoint`。本机缺 Unity Editor，尚未生成 Unity 场景或完成 03 / MainGame 联调。运行时 C# 已用 6000.0.65 参考程序集独立编译；编辑器和测试代码仅做语法检查。

## 网页原型与验证

在 `site/` 安装锁定依赖后运行 `npm run dev -- --host 127.0.0.1`，进入 `/shadow-lab.html`，或由主菜单进入“光影实验室”。Three.js 只负责光栅化；实验室关闭内置阴影，自主写入 RGB 编码深度、显示灰度图并比较接收点深度。

12/15 复测通过 `npm test`（全站 30 项，其中阴影 2 项）、`npm run build` 和 Chrome / SwiftShader 的 10 组阴影检查。近、中、远三个深度端点读回符合预期。35 个应受光地面采样点中，调整 Bias 后误判由 14 个降为 0 个。网页验证不能替代 Unity 验收。

复现：构建 `site/dist`，安装 Python Playwright 1.51.0，然后在仓库根目录运行：

```powershell
python tools/test_shadow_depth.py --browser '<Chrome executable>'
python tools/smoke_shadow_site.py --dist site/dist --browser '<Chrome executable>' --output artifacts/shadow
```

[实际网页原型截图](../../../../demo/shadow/shadow-lab.png)。所有演示几何由代码生成，无新增第三方模型或纹理；Three.js 沿用仓库 MIT 许可。
