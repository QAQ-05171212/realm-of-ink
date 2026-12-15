# 山河入墨 · 02 几何实验交付

先播放 [64 秒中文演示](geometry-demo.mp4)，再对照[建模技术说明](../../docs/GEOMETRY_MODELING.md)和[资源来源](../../docs/ASSET_LICENSES.md#geometry-02)。视频为 1280 × 720、24 fps、H.264，无声。前 52 秒取自 Unity 6000.0.65f1 临时工程的中文窗口截图，最后 12 秒为项目已有画面。每张停留 4 秒，不包含实时操作、性能测试或新游戏通关录像。

## 时间轴与答辩提示

| 时间 | 原图与数据 | 现场讲解 |
|---|---|---|
| 00:00–00:12 | 贝塞尔 [4 段](experiments/01-bezier-04.png) · [16 段](experiments/02-bezier-16.png) · [64 段](experiments/03-bezier-64.png) | 固定四个控制点。灰线只作参考，误差用解析曲线和折线在 4097 个相同参数位置的最大距离计算。 |
| 00:12–00:24 | 桥面 [4 段](experiments/04-bridge-04.png) · [32 段](experiments/05-bridge-32.png) · [128 段](experiments/06-bridge-128.png) · [采样 CSV](sampling.csv) | 32 段有 260 个三角形，128 段增至 1028 个。轮廓更接近抛物线，几何开销也增加。 |
| 00:24–00:40 | [实体](experiments/07-solid.png) · [线框](experiments/08-wire.png) · [顶点](experiments/09-vertices.png) · [法线](experiments/10-normals.png) | 桥面和侧面在硬边处分开顶点，避免法线跨面平均。橙线表示法线方向。 |
| 00:40–00:52 | [棋盘格](experiments/11-checker.png) · [桥面 UV](experiments/12-uv-deck.png) · [侧面 UV](experiments/13-uv-side.png) · [检测 CSV](bridge-audit.csv) | U 沿中心线累计，内外弯格宽会变化。12 组检查均通过，UV 面积检查不能排除拉伸。 |
| 00:52–01:04 | [怀士堂](huaishi.png) · [山河笔](brush.png) · [庭院过桥](journey-cross.png) | 组合建模、旋转剖面生成和桥梁碰撞分别展示几何技术的三种应用。 |

## Unity 复现与现场验收

1. 在完整仓库中用 Unity Hub 打开 code 文件夹，指定 6000.0.65f1。点击 Assets → Refresh，等编译完成。点击 Window → General → Console 检查红色错误。
2. 保持编辑模式，点击 Realm of Ink → Geometry → Sampling Lab。将「几何实验室」拖大到约 820 × 740。
3. 点「4.1 贝塞尔曲线」，按 4、16、64 段切换。64 段最大偏差应为 0.00081633。点表格行复查高亮和曲线同步。
4. 点「4.2 桥梁细分」，选 4、32、128 段。32 段应显示 272 顶点、260 三角形。点击底部复制按钮，在空白文本中粘贴，确认含表头和 12 行数据。
5. 点「4.3 网格验证」，先看直拱桥 32 段实体，再选 S 形弯桥，依次查看 8 段线框、16 段顶点、8 段法线。调回 32 段，选棋盘格，把俯仰拖到 90°。最后切到 UV 展开，比较桥面和正侧面。检查六项异常均为 0，复制网格 CSV 复核 12 行 PASS。
6. 关闭实验窗口。在 Project 中双击 Assets/RealmOfInk/Scenes/GeometryLab.unity。提示保存其他场景时先保留自己的编辑。点击 Play，点一下 Game。按 1 看曲线，2 后按 H 看主楼，3 左拖绘桥、T 切木纹、R 复位，4 看全笔，5 后按 W、V、N 切换叠加层。再次点击 Play 退出。
7. 如需补充连续操作录屏，在 Mac 上按 Shift + Command + 5，点「录制所选部分」，框住实验窗口，点「录制」。重复第 3 至 5 步，每个关键结果停留约 3 秒。点击菜单栏停止按钮，回放检查文字与画面边缘。避免录入个人通知。

## 交付范围

02 模块负责图元、曲线、网格生成、庭院细节、模型导入与查看。山河笔来自项目已有生成器。过桥画面还包含其他模块的场景、角色与集成工作。参考[模块分工](../../docs/TEAM.md)。离线资料包保留仓库相对路径，包含演示、数据、文档和相关源码供查阅。运行需要完整 Unity 工程及其依赖。
