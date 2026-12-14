# 05 / 12 月 14 日阴影原型

交付：自主生成光源深度贴图并显示，完成接收点深度比较。Unity 源码和场景生成器已提供；网页独立原型已实际运行，Unity 因本机未安装 Editor 尚未编译、生成场景或运行。

## 实现

- `ShadowMath.cs`：按观察基向量、点积与正交视体构造 V/P，再映射到纹理坐标。
- `CustomShadowMap.cs`、`Shaders/ShadowDepth.shader`：注册遮挡物，以独立 CommandBuffer / Shader 写入 RFloat 深度纹理，使用硬件深度附件选最近表面，不读取引擎阴影结果。
- `Shaders/ShadowSampling.hlsl`：世界到光源纹理的齐次转换，执行 `receiver - bias <= stored`；近 0 远 1，视体外默认受光。
- `ShadowLabControls.cs`、`Shaders/DepthPreview.shader`：独立控件和 F8 深度图预览。
- 实现现有 `IShadowProvider`，共享接口保持不变；当前仅支持单方向光、固定正交视体和不透明几何，要求 RFloat RT。接收材质为 05 验证用材质。

课件依据：04 的视图基变换与正交投影、08 的 Z-buffer。项目要求的 Shadow Mapping 是在这些基础上的两遍可见性扩展。按课件正交矩阵的近面 +1 / 远面 -1 约定，当前纹理深度对应 `(1-z_course)/2`；GPU 光栅化另用 `GL.GetGPUProjectionMatrix(P,true)` 适配，Unity 平台结果仍待实测。课件原件不随代码上传。

## Unity 运行

1. 用 Unity 6000.0.65f1 打开 `code/`，导入 URP 17.0.4。
2. 执行 **Realm of Ink → 05 → Create Missing ShadowLab**。
3. 打开生成的 `Assets/RealmOfInk/Scenes/ShadowLab.unity` 并 Play；F8 显示深度图。
4. Test Runner 运行 `RealmOfInk.Shadow.EditMode` 和 `RealmOfInk.Shadow.PlayMode`。GPU 测试需要图形设备。当前这些 Unity 测试均未运行。

生成器保留已有场景；首次实际导入后再保存并提交真实场景、材质、包锁及 Unity metadata。批处理入口：`RealmOfInk.Shadow.Editor.ShadowLabBuilder.CreateMissing`。

## 网页原型与验证

在 `site/` 安装锁定依赖后运行 `npm run dev -- --host 127.0.0.1`，进入 `/shadow-lab.html`，或由主菜单进入“光影实验室”。Three.js 只负责光栅化；实验室关闭内置阴影，自主写入 RGB 编码深度、显示灰度图并比较接收点深度。

已通过 `npm test`（15 项，其中阴影新增 2 项）、`npm run build`，以及真实 Chrome / RTX 4060 Laptop GPU 浏览器验收。阴影点与受光点实际接收 Shader 输出分别为 0 和 255。网页验证不能替代 Unity 验收。

复现：构建 `site/dist`，安装 Python Playwright 1.51.0，然后在仓库根目录运行：

```powershell
python tools/smoke_shadow_site.py --dist site/dist --browser '<Chrome executable>' --output artifacts/shadow
```

[实际网页原型截图](../../../../demo/shadow/shadow-lab.png)。所有演示几何由代码生成，无新增第三方模型或纹理；Three.js 沿用仓库 MIT 许可。
