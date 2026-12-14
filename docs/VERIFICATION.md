# 空间数学验证

独立 C# 编译和回归测试在 Windows Roslyn 4.12 与 GitHub Actions Linux .NET 8 上各通过 **47 项**。远程报告见 [Project checks](https://github.com/YYTbit/realm-of-ink/actions/runs/49063162573)。

主场景加入 6 项独立 C# 回归，用于验证机关可达性、闭门碰撞、切换中点、门内保护、反向切换和重玩。当前 Windows 独立回归共通过 53 项。浏览器阶段运行 15 项 JavaScript 测试，另在 Chrome 中执行从进入庭院到通关、重玩和实验室操作的端到端测试。

05 光影实验室增加 10 项浏览器检查，覆盖实际 GPU 深度与独立射线参考的对照、接收 Shader 输出、移动光源与遮挡物、Bias、贴图分辨率、PCF、开关、重置及手机布局。`tools/test_shadow_depth.py` 使用实际深度写入 Shader，以 uniform 注入 0、0.5、1 三个深度值并读回 GPU 编码结果，检查远平面浮点舍入边界。上述浏览器验证使用 SwiftShader，Unity 测试状态见功能进度。

```powershell
./tools/test-space.ps1
```

Windows 测试 XML 输出到 `artifacts/standalone/results.xml`。Actions 提供 `standalone-space-results` 下载。

| 测试组 | 覆盖 |
|---|---|
| View | 基向量、平移、旋转、参考 up 退化 |
| Perspective | 中心、屏幕边缘、近远平面 |
| Orthographic | 非对称视体、深度、平行射线 |
| Model | 平移、旋转、缩放、负缩放 |
| 投影往返 | 固定种子 314159，透视和正交各 512 点 |
| 射线求交 | 中心、边缘、有效命中、原点命中、平行、共面、背向 |
| 输入边界 | 零方向、无效 FOV、无效视体、奇异矩阵、非有限值 |

1,024 个往返样本中，Windows 与 Linux 最大世界坐标误差分别为 **0.000172579646 m** 和 **0.000151165324 m**。Unity 参考 API 对照、PlayMode、Windows、WebGL 和浏览器验证状态见 [功能进度](STATUS.md)。

SpaceCases.cs 同时由独立测试程序与 Unity EditMode 使用。UnitySpaceTests.cs 另行提供 Camera 与 TRS 对照测试，SceneSmokeTests.cs 检查两个生成场景的入口。
