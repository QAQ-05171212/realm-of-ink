# 当前状态

| 功能 | 进度 | 验证与下一步 |
|---|---|---|
| 共享接口 | v0.1 草案已实现 | 几何、视觉、阴影和战斗接入约定，团队确认后冻结 |
| 06 动画、物理与战斗 | [CombatLab](../code/Assets/RealmOfInk/Combat/README.md) 已完成两阶段战斗与旋转实验，模块 EditMode 11/11，Windows 独立构建解压后自动通关 | [录像、截图与数据](../demo/combat/README.md)。实测 6000.3.15f1，指定版本、MainGame 与 02 实体联调待验证。全量 EditMode 65/67，01 射线测试两例失败 |
| 空间数学 | Windows 和 GitHub Actions 各通过 47 项回归 | [测试报告](VERIFICATION.md)，Unity 参考对照待执行 |
| 集成场景 | MainGame、SpaceLab 序列化资源已提交 | [PR #1](https://github.com/YYTbit/realm-of-ink/pull/1) 包含 Unity 生成的场景、渲染配置和包锁文件；集成回归待执行 |
| Unity 导入与场景测试 | 04 提供了 InkLab 运行说明 | 见 [PR #1](https://github.com/YYTbit/realm-of-ink/pull/1)；自动 EditMode、PlayMode 与正式构建待执行 |
| 水墨与世界过渡 | 04 原型源码、材质、宣纸纹理和 InkLab 已提交 | 实现 IWorldVisual；主场景、光照及阴影联合验证待执行 |
| 山河笔样件 | 生成与网格检查通过 | [模型与预览](../demo/models)，Unity 导入待验证 |
| 网页连续关卡 | 《康园归卷》五章流程已构建，Chrome 键鼠通关回归通过 | 文脉、铜印、两界回廊、透视/正交观测，接入 06 两阶段战斗；实际检查读档、战败重试、结算、重玩和手机布局，共 10 项。见[试玩入口](https://yytbit.github.io/realm-of-ink/adventure.html)与[验证记录](VERIFICATION.md) |
| 网页庭院 | 原有 01 空间流程保留 | 相机、机关、世界切换、通门、结算和重玩，[庭院入口](https://yytbit.github.io/realm-of-ink/) |
| 网页空间实验室 | 浏览器版已构建与实测 | 环绕、透视和正交、工作平面拾取与视锥，[空间实验室](https://yytbit.github.io/realm-of-ink/space-lab.html) |
| Unity 01 流程与相机 | 源码已接入场景生成，流程内核 6 项测试通过 | Unity 导入、相机避障和场景运行待验证 |
| Unity WebGL 发布 | 工作流已编写 | 配置 Unity 许可并完成 Unity WebGL 浏览器验证后启用 |

| 课程功能 | 模块 | 进度 | 接入与验证 |
|---|---|---|---|
| Camera | 01 | 空间内核通过独立测试；交互相机待开发 | SpaceLab 与 Camera 对照 |
| Line / Cube | 02 | 图元、Cube 平移旋转缩放与庭院灰盒已实现 | GeometryLab 两轮视图切换通过，[图元](../demo/geometry/primitives.png)与[庭院](../demo/geometry/courtyard.png) |
| Bezier curve | 02 | 三次曲线采样与切线已实现 | ICurveSampler 已接入，IDrawFactory 待实现 |
| Transformation | 02、01 | TRS 数学通过独立测试；交互面板待开发 | Unity TRS 对照 |
| Phong lighting | 03 | 待接入 | LightingLab |
| Gouraud shading | 03 | 待接入 | 同模型对照 |
| Phong shading | 03 | 待接入 | 同模型对照 |
| Texture mapping | 04、03 | 04 已提交底图与宣纸纹理采样原型 | InkLab 与主场景联调 |
| Shadow | 05、03 | 12/15 新增直接光合成、动态遮挡物注册及联合场景生成器。运行时 C# 独立编译、网页深度与接收点验证通过 | [接入与运行](../code/Assets/RealmOfInk/Shadow/README.md)和[网页验证](VERIFICATION.md)。Unity Editor 编译、场景实测、03 与 MainGame 联调待执行 |
| Model import | 02 | 待实现 | 资源来源与导入 |
| Mesh viewing | 02 | 待实现 | 法线与网格统计 |
| 完整关卡 | 全模块 | 待集成 | 主场景、流程与重启 |
| 技术演示 | 全模块 | 待集成 | 独立场景与实际结果 |
| 发布构建 | 全模块 | 待验证 | Windows、WebGL 与课程包 |

功能进度以对应源码、测试报告和运行结果更新。独立 C# 回归、Unity 测试、集成场景与发布构建分别记录。
