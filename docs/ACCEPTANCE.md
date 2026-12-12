# 验收与阶段门槛

状态按 源码完成 → 编译通过 → 测试通过 → 集成通过 → 运行验收 记录。每个状态附命令、环境和证据路径。

## Phase 1

| ID | 门槛 | 证据 |
|---|---|---|
| P1-A | 独立仓库、目录、协作、版本候选与接口 | Git 提交、verify_repo.py |
| P1-B | View/Perspective/Ortho/TRS、投影反投影、射线平面求交 | 同一源码的独立 C# 回归测试及 Unity EditMode 测试 |
| P1-C | MainGame/SpaceLab 可重复生成，保留已有场景 | Unity 场景生成日志与导入后的 .meta/锁文件 |
| P1-D | Unity 参考 API 对照与场景冒烟 | EditMode/PlayMode XML |
| P1-E | WebGL、桌面构建与浏览器加载 | BuildReport、浏览器控制台和实际运行记录 |

工程源文件、场景生成、独立回归、Unity 测试和构建分别验收。基础门槛完成后推进相机、世界状态和关卡集成。

## 课程矩阵

| ID | 要求 | 模块 | 实际操作 |
|---|---|---|---|
| C01 | Camera | 01 | 相机、透视/正交、SpaceLab |
| C02 | Line/Cube | 02 | 运行时图元 |
| C03 | Bezier | 02 | 控制点、曲线与三维桥 |
| C04 | T/R/S | 02、01 | 已知坐标与变换对照 |
| C05 | 自主 Phong lighting | 03 | 环境、漫反射、镜面分量 |
| C06 | Gouraud | 03 | 顶点计算光照 |
| C07 | Phong shading | 03 | 法线插值、逐片元光照 |
| C08 | Texture mapping | 04、03 | UV 与纹理切换 |
| C09 | 自主 Shadow | 05、03 | 深度生成、采样比较、联合光照 |
| C10 | Model import | 02 | 来源、格式、导入尺度 |
| C11 | Mesh viewing | 02 | 网格、法线、三角面统计 |
| C12 | 完整游戏 | 全员 | 菜单至结算、重启 |
| C13 | PPT、现场演示、问答 | 全员 | 各人代码、实验和技术讲解 |
| C14 | 提交包 | 全员 | code、release、demo、README 与 PPT |

截图、数据和性能指标取自实际运行。实验注明相机、硬件、分辨率、参数和计时类型。
