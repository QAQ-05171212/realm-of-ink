# 资源来源

| 资源 | 来源与许可 | 用途 |
|---|---|---|
| 场景生成工具中的 Cube、Plane、Capsule、Sphere | Unity 内建图元 | 工程集成灰盒 |
| 灰盒材质 | 项目脚本建立 | 测试可辨识性 |
| 06 集成场景与验证素材 | 复用仓库 01 MainGame 和 02 Courtyard、ProceduralBridge、DrawFactory，角色与战斗由 06 生成 | demo/combat/integration 中录像和截图采自本项目 Windows Player，实验数据由 Unity 测试导出。无新增第三方美术或音频 |
| 06 学子、镇灵兽、试炼场与插值指针 | Combat/Studio.cs、CombatRig.cs、CombatLab.cs 和 Pigment.shader 原创生成，无外部模型、动画或贴图 | 以米为单位，n 边棱台每个网格 4n 个三角形，逐面法线，无贴图 UV。Windows 实测画面见 demo/combat。中文使用系统字体，未打包字体文件 |
| 山河笔模型样件 | 本项目程序化建模，生成源位于 tools/art/brush_study.py | 独立资产验证，OBJ、MTL 和模型预览位于 demo/models |
| 网页空间实验室 | Three.js，MIT，随网页附许可证 | 光栅化与浏览器参考相机 |
| 康园归卷网页场景与界面 | 01 关卡集成代码生成；校园主题沿用项目庭院的砖、瓦、廊与灯具元素 | 文脉探索、两界机关、相机与结算，中文采用系统字体 |
| 康园归卷角色和战斗 | 根据已合入 06 的 CombatRig.cs、Motion.cs 与 Encounter.cs 适配，原始提交 88e5ac3，作者 yxtcfx | 保留模块来源；网页显示和规则适配在 site/adventure-world.mjs 与 combat-adapter.mjs |
| 宣纸纹理 | 本项目程序化生成，生成源位于 code/Assets/RealmOfInk/NPR/Scripts/Editor/XuanPaperGenerator.cs | InkWash 材质纸纹，资产位于 NPR/Textures/XuanPaper_Seamless.asset |

山河笔样件以米为单位，笔尖在本地原点，笔杆沿 +Y。默认高度 0.741 m，32 个周向分段，共 866 个顶点、1,728 个三角面及五种材质。OBJ 检查覆盖面索引、UV 范围、单位法线、封闭边与一致绕序，重复导出字节一致。

新增原创模型记录作者或生成脚本、参数、单位、法线、UV、三角面统计和导入结果。第三方资源记录直接来源、许可版本和署名要求。程序化建模脚本集中放在 tools/art。

02 桥梁木纹由本项目 Geometry/BridgeTimber.cs 在运行时生成。512 × 512，随机种子 2026，每周期四块板，使用 URP Lit、Repeat 和多级纹理。

02 南校园庭院采用原创程序化建模，参考[中山大学新闻网对怀士堂的建筑介绍](https://www.sysu.edu.cn/news/info/2171/528891.htm)，按组员提供的参考照片重构双山墙、中央柱廊与两侧低翼，照片仅供造型参考。tools/art/CampusBuilder.cs 使用 Unity 内建图元，1 单位按 1 米设计，尺寸按关卡调整。主楼 19336 顶点、13752 三角形，庭院装饰 5616 顶点、2808 三角形，树冠与枝干 12936 顶点、18720 三角形。
