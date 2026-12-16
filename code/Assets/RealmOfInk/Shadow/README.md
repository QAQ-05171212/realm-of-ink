# 05 实时阴影与光照联调

05 用一个方向光、正交视体和 RFloat 纹理为不透明网格生成深度图。03 的光照材质采样这张图，05 提供独立验证材质。见[实测数据、Bias 对照和联合运行记录](../../../../demo/shadow/README.md)。

## 12/16 联合场景验收

打开 `Assets/RealmOfInk/Scenes/LightingShadowLab.unity` 并 Play，或在重新构建的 Windows 版首次施法前按 F4。无需重新生成场景。以下步骤用于验收新增的运行时联动。

1. 确认面板显示 1024、Bias 0.001 和 3 次绘制。F8 隐藏或显示灰度深度图，地面、球和方块应有可辨轮廓。
2. 用方向键改变照射方向。观察高光、地面阴影与深度图同时变化。T 切换 Phong / Gouraud，保持相机和模型不动。
3. 拖动遮挡物滑条或勾选 **Move occluder**。方块应从原位置水平移动，球体保持静止。取消 **Apply shadows to direct light** 后投影应消失，环境光和深度图应保留。
4. 固定光源和方块，选择 1×1 并将两种偏移调为 0。先单独增加常量 Bias，再调整斜率偏移。切换 3×3、5×5 与分辨率，观察边缘与接触位置。F1 从实验室返回游戏开场。

`Integration/JointShadowBinding.cs` 在场景加载后查找已配对的 03 控制器和 05 深度图组件。03 在 Update 写入向光向量，05 在 LateUpdate 对齐方向光，在相机渲染前生成深度图。仅联合实验室附加控件。当前 MainGame 和 CombatJourney 场景文件均未挂载这对组件，F4 会切换到独立的 LightingShadowLab。直接在编辑器打开实验室时，用停止播放退出。F1 返回键由游戏入口创建的导航组件提供。

## 03 在同一接收面调试

1. 在 03 的 URP Shader 中使用 `#pragma target 3.5` 或更高版本，先包含 `Core.hlsl`，再包含下方文件。传入世界坐标与世界法线，光照分量用线性颜色。示例中的 `diffuse`、`specular` 已包含光色、强度和材质系数。

   ```hlsl
   #include "Assets/RealmOfInk/Shadow/Shaders/ShadowSampling.hlsl"
   // 在片元函数中调用
   float3 color = ROI_ApplyShadow(positionWS, normalWS, ambient, diffuse + specular);
   ```

2. 按课件 06 将环境光与直接光分开。现有 [03 Shader](../Lighting/Shaders/Phong.shader) 调用 `ROI_ShadowVisibility`，返回 1 表示受光，0 表示遮挡。Phong 在片元采样，Gouraud 在顶点采样后插值，低细分地面的阴影边界可能较粗。使用现有光照合成函数时无需再调用 `ROI_ApplyShadow`。
3. 从 Project 选中已接入的材质，执行 **Realm of Ink → 05 → Create Missing ShadowComparisonLab**。打开 `Assets/RealmOfInk/Scenes/ShadowComparisonLab.unity`，在 Play 模式勾选 **03 / Use comparison material**。未选材质也可生成，之后将材质拖到 Custom shadow provider 的 **Comparison Material**。已有场景保留原样；03 的 `LightingShadowLab` 继续使用其原有入口。
4. 05 导出的表面向光方向为 `_ROI_ShadowLightDirection.xyz`，光色乘强度为 `_ROI_ShadowLightColor.rgb`。独立对照场景只替换材质，使用 03 的全局光照参数时还需要对应控制器。验证完整联动请直接使用上面的 F4 场景。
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
- `ShadowLabControls.cs` 和 `Shaders/Resources/DepthPreview.shader` 提供 F8 预览。打包后通过 Resources 加载灰度显示材质所用的 Shader。
- `ShadowFrame.WorldToShadowTexture` 乘世界坐标并除以 w 后得到左下原点的 UV 和归一化深度。无需再翻转 Y 或 Z。默认常量 Bias 为 0.001，斜率 Bias 为 0.0015。手动核对时先将斜率和 PCF 半径均设为 0。

课件依据：04 的视图基变换与正交投影、08 的 Z-buffer。项目要求的 Shadow Mapping 是在这些基础上的两遍可见性扩展。按课件正交矩阵的近面 +1 / 远面 -1 约定，当前纹理深度对应 `(1-z_course)/2`；GPU 光栅化另用 `GL.GetGPUProjectionMatrix(P,true)` 适配，Unity 平台结果仍待实测。课件原件不随代码上传。

## Unity 运行

1. 用 Unity 6000.0.65f1 打开 `code/`，导入 URP 17.0.4。
2. 执行 **Realm of Ink → 05 → Create Missing ShadowLab**。
3. 打开生成的 `Assets/RealmOfInk/Scenes/ShadowLab.unity` 并 Play；F8 显示深度图。
4. Test Runner 运行 `RealmOfInk.Shadow.EditMode` 和 `RealmOfInk.Shadow.PlayMode`。GPU 测试需要图形设备。新增的 `F4LabUsesOneLightAndPreservesCubePlacement` 检查方向同步、方块位移、深度图参数、03 地面材质的像素明暗以及退出重进后的状态。测试直接加载场景，F4、F8 和 F1 按键需要另行实测。

生成器保留已有场景。批处理入口为 `RealmOfInk.Shadow.Editor.ShadowLabBuilder.CreateMissing` 和 `CreateJoint`。本轮运行时 C# 已用 6000.0.65 参考程序集独立编译。编辑器和测试脚本通过语法检查，新增联动仍需 Unity Editor 和重新构建的 Windows 程序实测。

## 网页原型与验证

在 `site/` 安装锁定依赖后运行 `npm run dev -- --host 127.0.0.1`，进入 `/shadow-lab.html`，或由主菜单进入“光影实验室”。Three.js 只负责光栅化；实验室关闭内置阴影，自主写入 RGB 编码深度、显示灰度图并比较接收点深度。

在 site 下运行 `npm test` 和 `npm run build`，安装 Python Playwright 1.51.0 后从仓库根目录执行下列命令。硬件测量要求浏览器支持 GPU 计时，每轮 12 组参数各有 24 个有效计时样本。只做软件回归时去掉 `--hardware --benchmark --rounds 3`。

```powershell
python tools/test_shadow_depth.py --browser '<Chrome executable>'
python tools/smoke_shadow_site.py --dist site/dist --browser '<Chrome executable>' --hardware --benchmark --rounds 3 --output artifacts/shadow
```

[实际网页原型截图](../../../../demo/shadow/shadow-lab.png)。所有演示几何由代码生成，无新增第三方模型或纹理；Three.js 沿用仓库 MIT 许可。
