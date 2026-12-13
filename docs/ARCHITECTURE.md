# 工程架构

核心关卡以空间交互驱动绘画生成，再由光照、阴影、水墨与动画模块组成完整体验。各模块维护自己的代码与实验场景，通过共享契约接入。

```mermaid
flowchart LR
    A[输入与相机 01] --> B[空间拾取 01]
    B --> C[笔画与网格 02]
    C --> D[实体行为 06]
    E[世界逻辑 01] --> F[视觉过渡 04]
    G[光源深度 05] --> H[光照着色 03]
    C --> H
    D --> H
    H --> F
```

## 分层

| 层 | 目录 | 依赖与目的 |
|---|---|---|
| 数学内核 | Spatial/Math | System.Numerics；在 Unity 与独立 C# 测试中使用同一份源文件 |
| 共享契约 | Shared | Unity 基础数据类型；各模块的公共输入输出 |
| 空间适配 | Spatial/Runtime | 内核、共享契约；连接 Camera 与自主数学 |
| 独立模块 | Geometry、Lighting、NPR、Shadow、Combat | 共享契约；通过适配接入 |
| 工程工具 | Editor | 场景、URP 配置与构建入口 |
| 测试 | Tests/EditMode、Tests/PlayMode | 纯函数、Unity 参考 API、场景冒烟 |

数学内核使用列向量，矩阵存入 System.Numerics.Matrix4x4；列向量乘法在 SpaceMath.Transform 中显式计算。矩阵相乘使用基础库，矩阵逆使用基础库并检查有效性。View、Perspective、Ortho、TRS 的元素由项目代码构造。这样可以独立测试，同时保持 Unity 适配层较薄。

## 坐标与输入

1 unit = 1 m，世界 Y 向上，Transform 前向 +Z；CPU 相机前向 -Z。CPU NDC 深度为 [-1,1]，屏幕像素原点在左下角，Viewport 可带偏移。反投影需要像素和 NDC 深度；拾取射线由近远平面两个点构成。

CPU 数学用于空间交互和实验。GPU 阴影矩阵由 05 根据实际平台转换，颜色空间采用 Linear。各模块共同确认 URP 版本和 Renderer 配置。

| 输入 | 分配 |
|---|---|
| WASD、左键、空格、Q | 06 角色、攻击、闪避、锁定 |
| 鼠标右键拖动 | 01 视角预留 |
| E、绘画中的左键 | 01 协调模式，02 消费笔画 |
| R | 01 世界切换 |
| F1–F10 | 联合技术展示预留 |
| Esc | 菜单与退出绘画 |

绘画模式固定相机及工作平面，独占左键采样。战斗输入在退出绘画后恢复。世界切换在进度 0.5 时提交碰撞状态。切换开始前检查目标碰撞空间，过渡完成时发出世界变更事件。该约定由 01、04、06 联调验证。

物理查询通过场景上的 LayerMask 配置。建议层名称为 Player、CameraObstacle、WorldShared、WorldReality、WorldInk 和 CombatHitbox，首次集成时共同分配层号。相机避障查询 CameraObstacle 与当前世界遮挡物，绘画平面使用解析求交。渲染层由光照和阴影模块共用，深度与法线的请求在同一 URP Renderer 配置中维护。

## 场景与资产

MainGame 为模块集成灰盒，SpaceLab 为 01 独立实验。02–06 分别维护 GeometryLab、LightingLab、InkLab、ShadowLab、CombatLab。场景和 URP 资产通过 Unity Editor API 建立并保存；CreateMissing 保留已有场景。

资源统一为米制、Y up。模型交付包含来源、生成脚本或作者、法线、UV、三角面统计和碰撞代理。程序化资源放在 tools/art，资源清单见 ASSET_LICENSES.md。
