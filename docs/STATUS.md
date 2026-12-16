# 当前状态

## Windows 神笔与飞行

2026-12-16，Unity 6000.0.65f1。Windows x64 构建通过，EditMode 96/96，PlayMode 5/5。主线右键绘制，左键按距离执行近战和机关交互。空格升空，C 下降。河岸自动落地，右键连接金环，过桥后左键触发机关和开门。实验室保留独立操作。浏览器版保留三符印路线。

- **手绘冲击波** [笔迹](../demo/art/unity-freehand.png)按原始宽高比生成管状网格和拖尾，方向取松手时的视线。每段线与目标包围盒按相对运动做连续碰撞，选择最早的接触点。空心轮廓、分笔间隙、高速穿越薄墙和移动目标有独立测试。光塔按楼层解体，学院楼保留外观。
- **实机检查** 从解压后的程序运行 `tools/smoke_graphics.ps1`。两笔闪电生成 90 个三角形，飞行中命中次数为零。第一发命中金乌，第二发在塔前被陨星挡住，第三发用 18 个三角形的横线[击中光塔](../demo/art/unity-impact.png)，脱落 6 个构件。检查同时采集 Unity 音频、反射开关、空间实验室和光源深度图。
- **操作与战斗** PlayMode 验证飞行时场景原点保持稳定、落地、桥面、隔河点击无效与进入终战。关闭战斗回放后从第一人称发射横线，发射当帧及 0.12 秒后首领生命均为 360，随后为 324，命中一次。测试使用程序输入笔迹。手动操作见[运行说明](../release/README.md)。
- **解压回归** 压缩包逐文件核对 SHA-256 后，从解压目录启动程序，跑完战败、重试、胜利、重新游历、再次胜利。两次实际过桥高度峰值均为 1.627 米，主线九个节点各采集两种视角，共 18 帧。[第一人称兽群](../demo/art/unity-pack.png)和[长街](../demo/art/unity-street.png)来自该次运行。
- **模型与声音** 三维模型包收录 46 组网格，270,517 个顶点和 328,001 个三角形。导出使用 meshoptimizer 重排顶点和索引，核对每个三角形的有序顶点属性与重排前一致。五组音效包提取的 15 个文件与原件逐字节一致。验证脚本和来源见[资源说明](ASSET_LICENSES.md)。

## Windows 雨庭与图形学实验

2026-12-16，Unity 6000.0.65f1，Windows x64，RTX 4060 Laptop GPU。独立程序默认从第一人称进入计算机学院。雨庭用镜像视图矩阵和斜裁剪平面生成石板倒影。材质按世界坐标采样石板、砖墙和树皮纹理，雨滴扰动反射坐标。金乌由 [Blender 脚本](../tools/art/solar_bird.py)生成，导入网格为 17,832 个三角形。翼展由顶点着色器驱动，碎片按重力和一次反弹更新。

- 本机构建通过，EditMode 88/88，PlayMode 5/5。入口测试检查金乌面数、树木、莲台、石板纹理、相机、第一人称切换、画桥和识印。
- 从解压后的程序分别渲染[反射开启](../demo/art/unity-rain.png)和[反射关闭](../demo/art/unity-dry.png)，进入[空间实验室](../demo/art/unity-space.png)与[光影实验室](../demo/art/unity-shadow.png)，再回到主线。光影实验室从 IShadowProvider 读取 1024 × 1024 的光源深度图，Bias 为 0.001，深度范围为 0.3225 至 0.7430，水平方向相邻深度差超过 0.01 的像素对有 452 组。地面可覆盖整张深度图，检查物体边缘可排除单色清屏。
- 在仓库根目录用 PowerShell 运行 `./tools/unity.ps1 -Task Windows`，再运行 `./tools/package_windows.ps1`。打包脚本逐文件比对解压前后的 SHA-256，运行图形检查与双视角主线检查，在两项通过后更新压缩包。本次解压测试经过战败、重试、胜利、重新游历和再次胜利。两次均在第 528 个战斗步结算，保存了七个节点的两种视角共 14 张画面。日志和截图写入 `artifacts/unity`。采集通过相机离屏渲染完成，采样耗时不代表前台游戏帧率。

## 第一人称与 Windows 实机

2026-12-16，Unity 6000.0.65f1。I 切换视角，第一人称直接移动鼠标转头，Alt 切换光标，N 切换步伐起伏。护腕和山河笔跟随手臂运动，左手在发动技能时展开光印。两端从同一份[手部模型](../site/art/hands.mjs)生成网格。

- Unity 工程准备、EditMode 88/88、PlayMode 5/5 和 Windows x64 构建通过。PlayMode 在相机接口输入水平和垂直增量，检查镜头朝向、手部网格和角色显隐。
- 从 Windows 压缩包解压启动，自动走完战败、重试、胜利、重新游历、再胜。两次胜利各记录 528 个战斗步、2 笔投影和 6 个绑定实体。七个节点各保留两种视角的相机画面，采集不含界面。见[学院楼](../demo/art/unity-campus.png)、[第一人称施法](../demo/art/unity-first.png)和[红棉试炼](../demo/art/unity-guardian.png)。
- [网页第一人称入口](https://yytbit.github.io/realm-of-ink/adventure.html?view=first)通过 Chrome 键鼠通关回归 13 项。另有[鼠标专项测试](../tools/test_first_person.py)，覆盖转头、释放和恢复光标、落笔期间锁定朝向、术法、步伐、菜单与视角切换。[网页部署记录](https://github.com/YYTbit/realm-of-ink/actions/runs/49719848777)。
- 复测命令为 `tools/unity.ps1 -Task EditMode`、`tools/unity.ps1 -Task PlayMode`、`tools/unity.ps1 -Task Windows` 和 `tools/smoke_windows.ps1 -Frames`。网页用 Three.js 渲染，Windows 版由 Unity URP 构建。

## 东校园与第十日

2026-12-16。浏览器加入计算机学院楼、九鸟神树与本地神经网络识印，I 切换第一和第三人称。Chrome 均衡画质全程 11 项、造物馆及图志 8 项、Node 43 项通过。另以连续鼠标笔迹 Z、V、圆走完三波开场。八件 OBJ 和 Unity 关节网格包重复导出一致。[实机画面](../demo/art/east-campus.png)与[建模记录](art/VISUAL_UPGRADE.md)。

## 模块记录

| 功能 | 进度 | 验证与下一步 |
|---|---|---|
| 共享接口 | v0.1 草案已实现 | 几何、视觉、阴影和战斗接入约定，团队确认后冻结 |
| 02 绘画实体与建模 | IDrawFactory、手绘桥、木纹、校园模型与模型查看已合入 | [接线步骤](../code/Assets/RealmOfInk/Geometry/README.md)。最新 CombatJourney 复用 MainGame 的手绘桥；指定版本 macOS 自动与组员手测记录见下方，Windows 解压包已通过主线回归 |
| 03 光照与着色 | URP Phong/Gouraud、自主阴影采样与联合场景已合入，附同模型对照图 | [运行与截图](../code/Assets/RealmOfInk/Lighting/README.md)。退化方向和光泽指数边界待修订，动态光源与统一工程回归待验证 |
| 06 动画、物理与战斗 | [CombatJourney](../code/Assets/RealmOfInk/Combat/README.md) 叠加 MainGame，接入 02 实体、两阶段战斗和 BossDefeated 结算。模块 EditMode 15/15、PlayMode 2/2，解压包已通过战败、重试、胜利、重新游历、再胜 | [实录、实验数据与对照](../demo/combat/integration/README.md)。6000.3.15f1 下全量 78/80、3/4，基线 d6905d3 同样有两例射线和一例场景日志失败。6000.0.65f1 全量复测见上方，构建从 CombatJourney 启动 |
| 空间数学与流程 | Windows 独立回归通过 54 项，新增像素视口边界舍入检查 | [测试报告](VERIFICATION.md)，指定版本 Unity 投影与射线对照已通过 |
| 集成场景 | MainGame、SpaceLab 序列化资源已提交 | [PR #1](https://github.com/YYTbit/realm-of-ink/pull/1) 包含 Unity 生成的场景、渲染配置和包锁文件；主流程集成回归通过 |
| Unity 导入与场景测试 | 04 提供了 InkLab 运行说明 | 见 [PR #1](https://github.com/YYTbit/realm-of-ink/pull/1)；EditMode、PlayMode 与 Windows 构建结果见上方 |
| 水墨与世界过渡 | 04 RenderGraph 已接入 MainGame，保留现实材质并修正水墨纹理绑定、alpha 与描边步长 | 18 项 GPU 数学检查及四组 HLSL 独立编译通过；补充三项 Unity EditMode 测试，指定版本下场景、光照与阴影联合验证待执行 |
| 山河笔样件 | 生成与网格检查通过 | [模型与预览](../demo/models)，02 已提供 GeometryLab 导入与查看记录 |
| 康园山海网页关卡 | 八件原创模型、园林环境、文化图志、两界画面、三档画质与留影已接入 | 新版 Chrome 均衡画质实际键鼠通关回归 10 项通过；造物馆、GLB 回读、图志与画质分别验证。见[试玩](https://yytbit.github.io/realm-of-ink/)与[美术验证](art/VISUAL_UPGRADE.md) |
| 网页庭院 | 原有 01 空间流程保留 | 相机、机关、世界切换、通门、结算和重玩，[庭院入口](https://yytbit.github.io/realm-of-ink/courtyard.html) |
| 跨端美术资源 | 八件 OBJ、MTL、15 张 PNG、Unity 材质与展示场景工具已提交 | OBJ 索引、UV、法线与重复导出通过；Art 运行时代码独立 API 编译通过，Unity Editor 导入通过，材质及 04 联合效果待专项验收 |
| 网页空间实验室 | 浏览器版已构建与实测 | 环绕、透视和正交、工作平面拾取与视锥，[空间实验室](https://yytbit.github.io/realm-of-ink/space-lab.html) |
| Unity 01 流程与相机 | 源码已接入场景生成，流程内核 6 项测试通过 | Unity 导入与场景运行通过，避障细节待实机走查 |
| Unity WebGL 发布 | 工作流已编写 | 配置 Unity 许可并完成 Unity WebGL 浏览器验证后启用 |

| 课程功能 | 模块 | 进度 | 接入与验证 |
|---|---|---|---|
| Camera | 01 | 空间内核与跟随、环绕、避障代码已实现 | 独立数学回归通过，指定版本 Unity Camera 对照与主线回归通过 |
| Line / Cube | 02 | 图元、Cube 平移旋转缩放与庭院灰盒已实现 | GeometryLab 两轮视图切换通过，[图元](../demo/geometry/primitives.png)与[庭院](../demo/geometry/courtyard.png) |
| Bezier curve | 02 | 三次曲线采样与切线已实现 | ICurveSampler 已接入，IDrawFactory 已实现，主场景待联调 |
| Transformation | 02、01 | TRS 数学通过独立测试；交互面板待开发 | Unity TRS 对照 |
| Phong lighting | 03 | Shader、数学内核与联合场景已合入 | 退化输入边界及动态光源验收待完成 |
| Gouraud shading | 03 | 同模型切换与对照素材已合入 | 指定版本 Unity 中与 05 联合回归 |
| Phong shading | 03 | 逐片元着色与对照素材已合入 | 指定版本 Unity 中与 05 联合回归 |
| Texture mapping | 04、03 | 04 已提交底图与宣纸纹理采样原型 | InkLab 与主场景联调 |
| Shadow | 05、03 | 12/16 完成[深度图、Bias、PCF 和性能对照](../demo/shadow/README.md)。新增 F4 实验室控件与光向同步，运行时 C# 独立编译通过 | [复现及操作](../code/Assets/RealmOfInk/Shadow/README.md)。已有 Windows 联合场景深度读回记录。新控件、方向同步和 MainGame 接入待 Unity 实测 |
| Model import | 02 | 山河笔 OBJ/MTL 已导入 | GeometryLab 4，[实体](../demo/geometry/brush.png) |
| Mesh viewing | 02 | 运行时网格统计和叠加显示 | GeometryLab 5，[线框](../demo/geometry/wire.png)、[顶点](../demo/geometry/vertices.png)、[法线](../demo/geometry/normals.png) |
| 完整关卡 | 全模块 | CombatJourney 已接通手绘桥、双世界与战斗；网页五章流程通过键鼠回归 | Unity Windows 独立构建、全量编辑器测试和主线自动回归通过 |
| 技术演示 | 全模块 | 各模块已有独立场景，网页造物馆及空间、阴影实验室可运行 | Unity 指定版本逐项验收与最终演示材料待整理 |
| 发布构建 | 全模块 | Windows x64、Three.js 网页版已验证 | Unity WebGL 与最终课程包另行验收 |

功能进度以对应源码、测试报告和运行结果更新。独立 C# 回归、Unity 测试、集成场景与发布构建分别记录。

以下 02 的 Unity 运行记录与画面由模块提交者提供；本轮合入增加的独立编译及回归见[验证记录](VERIFICATION.md)。

### 02 程序化桥梁（GeometryLab）

Play 后按 3，选择 ProceduralBridge/BridgeMesh 调整参数。[实测画面](../demo/geometry/bridge.png)。Unity Play 模式直接调用视图切换，默认 32 段得到 272 顶点、260 三角形，中心向下射线命中桥面 Y=1.8。将高度设为 0、细分改为 8 后得到 80 顶点、68 三角形，命中 Y=0。切回图元及庭院后桥已隐藏，仅一台相机激活。键盘输入和角色行走待实测。

GeometryLab 按 3 支持鼠标绘桥。Play 模式向 SetStroke 注入正反两条 S 形样本，中心射线均命中 Y=1.8，法线 Y≈1，宽度 2.6，长度 0.2 的笔迹被拒绝，复位后包围盒尺寸为 10 × 2.3 × 2.6。[样本截图](../demo/geometry/stroke.png)。实际鼠标拖动与主场景接口联调待验证。

### 02 木板纹理验证

GeometryLab Play 模式下，[默认桥](../demo/geometry/timber.png)及 [S 形样本](../demo/geometry/timber-curve.png)各 260 个三角形，中心线累计 U 分别为 10.806 和 12.598。检查所有面含端面，未发现 UV 零面积、绕序与法线方向冲突、非单位法线或切线与法线不正交。程序切换[纯色对照](../demo/geometry/timber-plain.png)，实体 T 键待人工复核。

### 02 南校园庭院

GeometryLab 已在 Play 模式验证[全景](../demo/geometry/campus.png)和[主楼](../demo/geometry/huaishi.png)切换逻辑，均为单相机。沿 X=0、Y=1、Z=-6.15 至 7.15 做半径 0.3 的球形扫掠，忽略触发器后无阻挡。实体 H 键与 MainGame 角色通行待联调。

### 02 山河笔

Play 实测导入 957 个渲染顶点、957 条法线、957 个 UV、1728 个三角形和 5 个材质槽。程序调用 1 → 2 → 3 → 5 → 4 → 2，均只有一台活动相机。截图为相机直接渲染，未包含 GUI。键鼠操作待人工复核。

### 02 绘画实体工厂

在临时 Unity 6000.0.65f1 工程以 origin/main c3798dd 叠加本地 Geometry 和 GeometryLab，批处理 Play 模式 13 项检查通过。01 SpacePickerComponent 的三次像素投影可生成桥，清空或修改调用端输入后中心射线命中 Y=1.8，渲染与碰撞共用网格。06 CombatLab.BindDrawing 接受 Sword、Shield，关闭传入碰撞体，连续重复 Sword 被拒绝并保留调用方所有权，灵力从 100 到 48。GeometryLab 连续重画及无效输入仅保留一座活动桥，切换庭院后隐藏。主场景鼠标输入、角色过桥及完整战斗回归待联合验证。接线说明见 [Geometry README](../code/Assets/RealmOfInk/Geometry/README.md)。

### 02 与 01 本地 MainGame 绘桥关卡

出生后按 B [俯视河面](../demo/geometry/river-draw.png)，按住左键从一个金环拖到另一个，松手[生成木桥](../demo/geometry/river-bridge.png)。两岸均可起笔，吸附半径 0.72，轨迹的横向偏移决定桥的弯曲。B 或 Esc 取消，失败保留旧桥。W 沿中线过河，到对岸按 E 激活机关、R 切换画境，穿门抵达怀士堂。重开清除桥梁。

Unity Play 模式程序调用验证 14 项通过，覆盖无桥拦截、绕行、两端吸附、无效输入、取消和保留原桥、桥面升降与侧向限位、机关、通关及重开。直桥中心角色 Y=1.551。手动键鼠操作待复核。

### 02、04、06 庭院与战斗联调（12 月 15 日）

单独打开 Combat/CombatJourney.unity。庭院按 B 左键连接金环，沿桥过河，E 激活金印，R 切换画境，走到出口进入战斗。F8 自动演示。MainGame 单独打开可测试绘桥。

Unity 6000.0.65f1 编辑器批处理实测通过。用投影坐标模拟采样，验证无桥阻挡、成桥后桥面可走且侧面不可走、庭院与桥梁进入 InkWorld 层、水墨进度由 0 经中间值达到 1 并开门。自动流程两轮桥面峰值均为 0.651，首轮战败重试后胜利，重回庭院后第二轮胜利。集成版实体按键、鼠标和最终水墨画面待人工复核，未验证独立构建。

### 02 集成版手测与中文提示修复

组员已完成集成版手测。Mac 上缺少微软雅黑导致提示空白，改为从已安装字体中检查中文字形。Unity 6000.0.65f1 在 macOS 选用 Arial Unicode MS，修复后的自动演示完成过桥、开门、战斗和胜利结算。首次载入的早期帧出现亮青色，上桥时材质正常。Windows 和独立构建待验证。

[角色过桥](../demo/geometry/journey-cross.png) · [水墨切换](../demo/geometry/journey-ink.png) · [红棉试炼](../demo/geometry/journey-battle.png)

### 02 曲线采样与桥梁细分（12 月 15 日）

Unity 6000.0.65f1 临时工程导入 Geometry 与 Shared 源码，编辑器编译及 GeometryExperiments.Verify 批处理通过（退出码 0）。[12 行实测数据](../demo/geometry/sampling.csv)覆盖 4 至 128 段，两组最大同参数偏差逐档下降，桥梁顶点与三角形计数、抛物线偏差均通过校验。[操作与方法](../code/Assets/RealmOfInk/Geometry/README.md)。仅增加编辑器实验，本轮未实测窗口交互、主工程集成及独立构建。

### 02 桥梁网格验证 4.3（12 月 15 日）

Unity 6000.0.65f1 临时工程 Geometry + Shared 编译、GeometryExperiments.Verify 批处理通过（退出码 0）。[直桥与固定 S 形 SetStroke 各六档](../demo/geometry/bridge-audit.csv)均通过索引、退化面、单位法线、绕序、外向法线和 UV 面积检查。异常副本触发六项检测。32 段 S 形桥的五种三维视图和六个 UV 分面通过 CPU 非空绘制检查。4.1、4.2 数据与上次一致。[复现说明](../code/Assets/RealmOfInk/Geometry/README.md)。未人工确认窗口交互或棋盘格拉伸，未运行主工程、游戏回归或构建。

### 02 中文几何实验室 4.5（12 月 15 日）

[中文操作说明](../code/Assets/RealmOfInk/Geometry/README.md)。Unity 6000.0.65f1 临时工程编辑器自动打开窗口，在 560 × 620 和 820 × 740 下程序切换三个页签和六个网格视图，均记录到重绘。字体 Arial Unicode MS，字形“桥”检查通过。Verify 复测退出码 0，两份 CSV 共 24 行数据与原记录一致。未逐像素检查排版，未手测点击、剪贴板或主工程游戏流程，未构建。

### 02 建模技术与来源 4.4（12 月 15 日）

[建模说明](GEOMETRY_MODELING.md)及[资源台账](ASSET_LICENSES.md#geometry-02)已补齐。Python 临时重导出山河笔，OBJ、MTL 与展示及 Unity 导入副本的 SHA-256 分别一致。OBJ 有 866 个位置、957 组唯一索引组合、1728 个三角形。读取三份校园 Mesh 资产共 37888 顶点、35280 三角形。此次为文档和资源核查，沿用已有 Unity 导入记录，未重新烘焙、运行主场景或构建。组员参考照片未见单独转载授权记录。

### 02 实验交付 4.6（12 月 15 日）

Unity 6000.0.65f1 独立临时工程由编辑器脚本切换中文窗口，选取 13 张 1560 × 1320 实验截图。Verify 输出与两份 CSV 一致。加入 3 张现有项目画面，制成 [64 秒中文无声演示](../demo/geometry/geometry-demo.mp4)，H.264、1280 × 720、24 fps。已本地解码检查 16 个画面。[截图索引与复现清单](../demo/geometry/README.md)。未录制连续鼠标操作，未手测剪贴板、主工程或独立构建。

### 02 怀士堂独立预览 5.1–5.4（12 月 15 日）

Unity 6000.0.65f1 工程副本增加临时截图依赖 imageconversion，运行 GeometryLab Play 测试退出码 0。主楼新网格 59640 顶点、25992 三角形、11 子网格。逐三角形检查空间叉积模小于 1e-8 和 UV 叉积模小于 1e-9 的计数均为 0。程序调用原版、精细版切换验证网格引用恢复。相机直接渲染[正面](../demo/geometry/huaishi-front.png)、[斜视](../demo/geometry/huaishi-angle.png)、[近景](../demo/geometry/huaishi-detail.png)，不含 GUI。未手测按钮、性能、MainGame 或水墨联调。保留原预制体、场景、碰撞及主项目包配置。

### 02 庭院景观 5.5（12 月 16 日）

已移除建筑对比按钮及切换方法。Unity 6000.0.65f1 工程副本 GeometryLab Play 批处理退出码 0。[全景](../demo/geometry/garden.png)和[中轴](../demo/geometry/avenue.png)。新增景观合并网格 100910 顶点、37618 三角形，未检出退化面。程序调用近景往返及视图 1 → 2 后网格引用不变。X=0、Y=1、Z 从 -6.15 到 7.15 做半径 0.3 的球扫，忽略触发器后 0 命中。SealPlaceholder 保留停用及触发器设置。未验证实体键鼠、性能、MainGame 河岸、水墨或独立构建。

### 02 合并与主楼试装（12 月 16 日）

task02-geometry 本地合并 c55e475（main 3bd9716）。Unity 6000.0.65f1 工程副本编译、GeometryExperiments.Verify、GeometryLab 视图切换通过。CombatJourney 加载的 MainGame 使用 19336 顶点怀士堂、12936 顶点榕树，无 Kangleyuan Backdrop。独立复测先打开已保存的 SpaceLab 后生成 KangleyuanArt 展示场景（未保存空场景会阻止附加创建），仅在副本的 MainGame 加载回调挂载 HallPreview，两轮主楼均为 59640 顶点。基线及试装的 -journeySmoke 均通过过桥、开门、战败重试、胜利、重开再胜，桥面峰值 0.651，退出码 0。未替换仓库主场景。CampusLandscape 连续路面与河段 Z=-5.1 至 -2.55 重叠，不能原样移入。未验收试装的水墨画面、帧率或独立构建。

### 02 主游戏接入 5.6（12 月 16 日）

Unity 6000.0.65f1 工程副本，MainGame 主楼 59640 顶点、25992 三角形。南庭花木 2768 三角形，局部 Z 最小约 2.43，无新增碰撞。原榕树保留。未改场景、预制体或渲染设置。[操作和截图](../code/Assets/RealmOfInk/Geometry/README.md)。

- 无桥移动被拦，投影采样连接两岸金环，桥中有支撑、桥侧无支撑，无效重画保留原桥。接入前后俯视 PNG 字节一致。主楼与花木均在 InkWorld 层，切换经过中间进度并开门。固定机位画境门窗对比偏低、灌木部分朝光面偏白。
- GeometryLab 和几何实验回归通过。CombatJourney 加载 MainGame 两次，均为精细版主楼。过桥峰值 0.651，战败、重试、胜利、重开、再胜通过，自动检查错误数 0。
- Apple M5，编辑器批处理，临时副本增加 imageconversion 供截图。相机位于 (0,2.3,3.34)，朝向 (0,2.5,8)，视场角 72°，1280×720。每种状态预热后测 180 次 Camera.Render 加单像素同步回读，毫秒中位数 / P95。现实从 1.04 / 2.96 到 0.73 / 1.94，画境从 1.11 / 2.33 到 1.18 / 1.76。单轮固定视角数据有波动，不代表整帧、独立构建 FPS 或场景加载开销。未手测键鼠。

### 12 月 16 日 · main 90ab14b 启动复核

Unity 6000.0.65f1 干净副本首次编译报 CS0104（Lighting/Editor/MainGameLightingBuilder.cs 第 122 行）。本地限定为 UnityEngine.Object 后，以 CombatJourney 为唯一初始场景执行 -journeySmoke。自动过桥、开门、战败重试、胜利、重开再胜通过，编辑器退出码 0。未测试实体键鼠或独立构建。庭院自动演示键为 F8，B 进入绘桥。

### 12 月 16 日 · 庭院两倍预览

验收目标为怀士堂、庭院及绘桥交互同步放大，角色与战斗保持原尺寸。停止播放时在 Realm of Ink → Geometry → Double Campus Preview 切换，仅编辑器本次会话有效。Unity 6000.0.65f1 独立副本从 CombatJourney 进入，使用临时脚本和截图模块，对照 1× / 2× 实测怀士堂包围盒宽 9.19 / 18.38，出生点 Z 为 -6.15 / -12.30。河道阻挡、屏幕坐标绘桥、桥面与桥外判定和机关切换通过。2× 的 -journeySmoke 战败、重试、胜利、重开再胜通过，退出码 0。demo/geometry/scale-1x.png 和 scale-2x.png 为出生视角，scale-2x-hall.png 为临时取景。未实测手动键鼠或独立构建。

### 12 月 16 日 · 2.5 倍校园预览

Campus Preview 2.5x 替换原两倍选项，保留原尺寸角色和 1× 默认值。Unity 6000.0.65f1 独立副本实测怀士堂宽 22.98，出生点 Z 为 -15.38。河道阻挡、绘桥、桥面和机关切换通过，-journeySmoke 战败、重试、胜利、重开再胜通过，退出码 0。demo/geometry/scale-2.5x.png 为出生视角，scale-2.5x-hall.png 为临时取景。未实测手动输入及打包。

### 12 月 16 日 · 主游戏校园环境细化

验收目标为改善庭院近景，保留绘桥路径与开门逻辑。MainGame 运行时生成瓦墙、榕树、花坛、门楼、岸石、水草和水面纹理，门饰挂在 GateStub 下。无新增碰撞体或外部素材。Unity 6000.0.65f1 独立副本由 CombatJourney 进入，1× 和 2.5× 均通过河道阻挡、绘桥采样、桥面判定及门饰开关检查。2.5× 自动战败、重试、胜利、重开再胜通过，退出码 0。截图见 demo/geometry/garden-1-bridge.png 及 garden-2.5-*.png。未测帧率、手动键鼠或独立构建。

### 12 月 16 日 · MainGame 默认使用 2.5 倍校园

已移除上述临时预览菜单。直接运行 CombatJourney 即可，主游戏在运行时缩放庭院、河道、绘桥及机关，保留角色尺寸、移动速度和战斗场地。Unity 6000.0.65f1 独立副本无预览参数实测怀士堂宽 22.98，出生点 Z 为 -15.38。河道阻挡、屏幕采样绘桥、桥面判定、门饰随机关开关通过。默认比例下 -journeySmoke 战败、重试、胜利、重开再胜通过，退出码 0，错误数 0。尚未验证独立构建、帧率或手动输入。

## 2026-12-16 · 应龙守印人

验收目标为开场可操作、手绘驱动场景、战斗反击与完整入口。Unity 构建首场景及初始化注册均指向 CombatJourney。加入 J 引雷、K 逐电、L 应龙降世、手绘远山、G 实时数据和 H 彩铅着色。保留单独打开 MainGame 的实验路径。

独立检查通过 8 组托管 API 编译，NUnitLite 执行 4 项觉醒测试和 9 项战斗回归，13 项通过。两项依赖原生四元数运算的测试留给 Editor 执行。网页 41 项 Node 测试、生产构建、7 套模型与 15 张贴图校验通过。Chrome 新路线 9 项交互检查通过，覆盖无册页通关、存档、手绘飞行、战败重试和重玩。造物馆及图志等 8 项检查通过。[飞行实机画面](../demo/art/flight.png)来自网页。
