# 验证记录

2026-12-15，02 的绘画工厂、桥梁与查看器和 05 的光照接入更新完成源码集成。Shared、Geometry 与 Shadow 运行时 C# 使用 Unity 6000.0.65 托管程序集独立编译通过。05 投影与深度约定的 29 项独立算例在 .NET 8 宿主通过，覆盖三个光向、近远平面、中心与边界点及退化视体，最大坐标误差为 1.2287812×10⁻⁷。实际 `ShadowSampling.hlsl` 使用独立宏绑定，通过 D3DCompile 的 vs_4_0、ps_4_0、vs_5_0、ps_5_0 四组编译检查。Unity Editor、URP 场景运行及 GPU PlayMode 验收分别执行和记录。

05 的材质对照入口使用 `ShadowComparisonLab`，03 的 `LightingShadowLab` 保留现有场景与入口。02 导入的山河笔 OBJ 与原创文件 SHA-256 一致。合并状态文档时保留网页连续关卡、阴影接入与各模块运行记录。

独立 C# 编译和回归测试在 Windows Roslyn 4.12 与 GitHub Actions Linux .NET 8 上各通过 **47 项**。远程报告见 [Project checks](https://github.com/YYTbit/realm-of-ink/actions/runs/49063162573)。

主场景加入 6 项独立 C# 回归，用于验证机关可达性、闭门碰撞、切换中点、门内保护、反向切换和重玩。当前 Windows 独立回归共通过 53 项。浏览器阶段共运行 30 项 JavaScript 测试，其中新增关卡流程 8 项、06 战斗适配 7 项，另在 Chrome 中执行实际操作回归。

2026-12-15，《康园归卷》在 Windows Chrome / SwiftShader 完成 10 项端到端检查。脚本通过键盘、按钮与实际场景字环点击，从新游戏依次跑过收集、错误铜印次序、正确续卷、两界回廊和两种投影观测；随后真实战败并重试，保留解谜进度，完成 Boss 两阶段战斗、走向出口、结算与重玩。同时检查游戏自行写入的存档在刷新后继续、暂停冻结计时和 390 px 手机布局。此次完整脚本墙钟时间 119.76 秒，属于已知路线的自动操作，玩家时长由探索和战斗过程决定。浏览器脚本错误为 0。

新增数学与流程回归覆盖碰撞扫掠、攻击生效时段、体力消耗、闪避/结界、飞剑元素快照、死亡冻结、两阶段胜利事件、关门保护、世界切换中点、投影次序及存档依赖校验。浏览器战斗适配自已合入的 06 `Encounter.cs`，原 Unity 源码保持独立；网页的 Three.js 光照与引擎阴影用于试玩场景，03/05 的课程实现按各模块场景验收。

相机对建筑包围盒扩展 0.45 m 后检查视线，遇到遮挡自动缩短跟随距离，近处文字逐渐淡出。修正后完成至观测台、暂停与手机布局的 7 项浏览器回归，并检查穿门后实际画面，角色与前方道路保持可见。投影操作回归等待界面完成渲染后再点击字环，避免低帧率环境中使用前一帧坐标。

```powershell
npm --prefix site test
npm --prefix site run build
python tools/smoke_adventure_site.py --dist site/dist --browser 'C:/Program Files/Google/Chrome/Application/chrome.exe' --full
```

完整运行生成 `artifacts/adventure/results.json` 与实际画面。GitHub Pages 工作流同时执行此脚本并上传 `browser-verification`，构建在通过回归后部署。Unity 编译、PlayMode 和统一工程集成结果继续在[功能进度](STATUS.md)分别记录。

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
