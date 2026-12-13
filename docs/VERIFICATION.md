# 空间数学验证

2026-12-13，Windows，Visual Studio Roslyn 4.12，System.Numerics。

```powershell
./tools/test-space.ps1
```

独立 C# 编译和回归测试实际执行，结果为 **47 passed，0 failed**。XML 输出到 artifacts/standalone/results.xml。

| 测试组 | 覆盖 |
|---|---|
| View | 基向量、平移、旋转、参考 up 退化 |
| Perspective | 中心、屏幕边缘、近远平面 |
| Orthographic | 非对称视体、深度、平行射线 |
| Model | 平移、旋转、缩放、负缩放 |
| 投影往返 | 固定种子 314159，透视和正交各 512 点 |
| 射线求交 | 中心、边缘、有效命中、原点命中、平行、共面、背向 |
| 输入边界 | 零方向、无效 FOV、无效视体、奇异矩阵、非有限值 |

1,024 个往返样本的最大世界坐标误差为 **0.000172579646 m**。这是指定参数下的 CPU 数学结果。Unity 参考 API 对照、PlayMode、Windows、WebGL 和浏览器验证的状态分别记录在 STATUS.md。

SpaceCases.cs 同时由独立测试程序与 Unity EditMode 使用。UnitySpaceTests.cs 另行提供 Camera 与 TRS 对照测试，SceneSmokeTests.cs 检查两个生成场景的入口。
