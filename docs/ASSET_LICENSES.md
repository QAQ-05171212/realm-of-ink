# 资源来源

| 资源 | 来源与许可 | 用途 |
|---|---|---|
| Unity 网格导出 | [meshoptimizer 1.3.0](https://github.com/zeux/meshoptimizer)，MIT | 构建时按关节优化三角形与顶点访问顺序。 |
| 东校园雨景贴图 | Poly Haven 的 [Stone Tiles 03](https://polyhaven.com/a/stone_tiles_03)、[Brick Wall 001](https://polyhaven.com/a/brick_wall_001)、[Bark Brown 02](https://polyhaven.com/a/bark_brown_02)，[CC0](https://polyhaven.com/license) | Monsoon 目录保留原始 1K JPG。三组使用颜色与 OpenGL 法线贴图，石板和砖墙另有遮蔽、粗糙度、金属度合并贴图。 |
| 金乌与日轮 | 原创 [Blender 脚本](../tools/art/solar_bird.py)、[日轮和莲座](../site/art/sunbird.mjs) | 用 Blender 4.5.18 LTS 在后台运行脚本，保存可编辑模型并输出三角网格。网页和 Unity 共用导出数据。 |
| 木棉、蕨类与纸灯 | 本项目 [grove.mjs](../site/art/grove.mjs) | 曲线扫掠枝干、折叠叶面、旋转曲面灯笼。 |
| 场景生成工具中的 Cube、Plane、Capsule、Sphere | Unity 内建图元 | 工程集成灰盒 |
| 灰盒材质 | 项目脚本建立 | 测试可辨识性 |
| 06 集成场景与验证素材 | 复用仓库 01 MainGame 和 02 Courtyard、ProceduralBridge、DrawFactory，角色与战斗由 06 生成 | demo/combat/integration 中录像和截图采自本项目 Windows Player，实验数据由 Unity 测试导出。无新增第三方美术或音频 |
| 06 学子、镇灵兽、试炼场与插值指针 | Combat/Studio.cs、CombatRig.cs、CombatLab.cs 和 Pigment.shader 原创生成，无外部模型、动画或贴图 | 以米为单位，n 边棱台每个网格 4n 个三角形，逐面法线，无贴图 UV。Windows 实测画面见 demo/combat。中文使用系统字体，未打包字体文件 |
| 山河笔模型样件 | 本项目程序化建模，生成源位于 tools/art/brush_study.py | 独立资产验证，OBJ、MTL 和模型预览位于 demo/models |
| 网页空间实验室 | Three.js，MIT，随网页附许可证 | 光栅化与浏览器参考相机 |
| 康园归卷网页场景与界面 | 01 关卡集成代码生成；校园主题沿用项目庭院的砖、瓦、廊与灯具元素 | 文脉探索、两界机关、相机与结算，中文采用系统字体 |
| 康园归卷初版角色及战斗规则 | 根据已合入 06 的 CombatRig.cs、Motion.cs 与 Encounter.cs 适配，原始提交 88e5ac3，作者 yxtcfx | 战斗规则继续由 combat-adapter.mjs 适配，节点动作根据状态驱动新版外观 |
| 康园山海建筑、异兽与角色外观 | 本项目 site/art/geometry.mjs、campus.mjs、creatures.mjs 原创生成，固定种子 1924 | 七件模型导出至 Art/Kangleyuan；位置、UV、法线、单位、哈希和三角面见 model-manifest.json |
| 砖石、木纹、织物、琉璃、鳞甲及叶簇贴图 | 本项目 site/art/materials.mjs 原创程序化生成 | 15 张 512 × 512 PNG，包含颜色、切线空间法线及叶片透明通道 |
| 天空、山峰、谷雾、水庭与浮动微粒 | 本项目 site/art/environment.mjs 原创几何与 Shader | 网页实时场景；环境光和渲染辅助采用 Three.js MIT 组件 |
| 造物馆、GLB 导出与回读 | Three.js 的 OrbitControls、GLTFExporter、GLTFLoader，MIT | 许可证位于 site/public/three-license.txt；模型内容由本项目生成 |
| 康园山海图志 | site/culture.mjs 原创撰写，引用中山大学官方建筑与校训资料及公有领域古籍 | 各条目附直接出处，建筑和异兽造型按游戏进行艺术演绎；详见 docs/art/VISUAL_UPGRADE.md |
| 宣纸纹理 | 本项目程序化生成，生成源位于 code/Assets/RealmOfInk/NPR/Scripts/Editor/XuanPaperGenerator.cs | InkWash 材质纸纹，资产位于 NPR/Textures/XuanPaper_Seamless.asset |

山河笔样件以米为单位，笔尖端面位于本地 Y = 0，端面中心沿 X 偏移 0.004 m，笔杆沿 +Y。默认高度 0.741 m，32 个周向分段，共 866 个顶点、1,728 个三角面及五种材质。OBJ 检查覆盖面索引、UV 范围、单位法线、封闭边与一致绕序，重复导出字节一致。

新增原创模型记录作者或生成脚本、参数、单位、法线、UV、三角面统计和导入结果。第三方资源记录直接来源、许可版本和署名要求。程序化建模脚本集中放在 tools/art。

02 桥梁木纹由本项目 Geometry/BridgeTimber.cs 在运行时生成。512 × 512，随机种子 2026，每周期四块板，使用 URP Lit、Repeat 和多级纹理。

02 南校园庭院采用原创程序化建模，参考[中山大学新闻网对怀士堂的建筑介绍](https://www.sysu.edu.cn/news/info/2171/528891.htm)，按组员提供的参考照片重构双山墙、中央柱廊与两侧低翼，照片仅供造型参考。tools/art/CampusBuilder.cs 使用 Unity 内建图元，1 单位按 1 米设计，尺寸按关卡调整。主楼 19336 顶点、13752 三角形，庭院装饰 5616 顶点、2808 三角形，树冠与枝干 12936 顶点、18720 三角形。

<a id="geometry-02"></a>
## 02 几何模块模型与参考来源

[建模技术、统计口径与复现步骤](GEOMETRY_MODELING.md) · [Geometry 模块](../code/Assets/RealmOfInk/Geometry)

| 资源 | 可追溯来源 | 使用范围与许可记录 |
|---|---|---|
| 怀士堂、庭院装饰、榕树 | [CampusBuilder.cs](../tools/art/CampusBuilder.cs)，仓库引入提交 f2544b0。造型参考见上文校方文章及组员照片 | 项目组合建模，使用 Unity 内建图元。参考照片未作为纹理打包。现有记录未列照片作者及转载授权，交付材料使用项目画面 |
| 山河笔及五种材质 | [brush_study.py](../tools/art/brush_study.py)，仓库引入提交 6044749，生成 [OBJ](../demo/models/brush-study.obj) 与 [MTL](../demo/models/brush-study.mtl) | 项目已有程序化样件，02 在 GeometryLab 中导入与查看。生成源和导入工作分别记录，未引入下载模型或外部贴图 |
| 拱桥与木纹 | [ProceduralBridge.cs](../code/Assets/RealmOfInk/Geometry/ProceduralBridge.cs)、[BridgeTimber.cs](../code/Assets/RealmOfInk/Geometry/BridgeTimber.cs) | 项目运行时生成 Mesh 和纹理，使用工程 URP 材质 |
| 绘画实体与实验叠加层 | [DrawnEffect.cs](../code/Assets/RealmOfInk/Geometry/DrawnEffect.cs)、[BrushViewer.cs](../code/Assets/RealmOfInk/Geometry/BrushViewer.cs)、[BridgeAudit.cs](../code/Assets/RealmOfInk/Geometry/BridgeAudit.cs) | 实体网格、辅助线和棋盘格由代码生成，无外部模型文件 |
| 实验窗口中文字体 | [ChineseHudFont.cs](../code/Assets/RealmOfInk/Shared/ChineseHudFont.cs) 选择设备已安装字体 | 本机记录为 Arial Unicode MS，项目不分发字体文件 |

上表记录项目内来源与使用方式。未给项目自制资源另行指定对外发行许可证。引用其他模块成果时保留各模块已有署名记录。

02 怀士堂精细版（5.1–5.4）由 HallGeometry.cs、HallFacade.cs 在 GeometryLab 运行时生成，四张材质纹理均由代码计算。用户提供的建筑照片仅作比例与构件参考，未作为贴图或交付图片收录。huaishi-front、huaishi-angle、huaishi-detail 为项目 Unity 相机渲染。

02 庭院景观由 Geometry/CampusLandscape.cs 程序生成，参考用户提供的校园树木和灌木外观。花窗、花坛与铺地为场景设计，未使用照片贴图。garden、avenue、gardenSide、hallgarden 为 Unity 相机截图。

## 东校园与第十日

学院楼、青铜神树、神鸟、未来天际线与守印人的头部曲面和关节几何由项目代码生成。东校园建筑参考 [2016 年会议手册第 22 个 PDF 页面](https://icdh2016.github.io/ICDH2016/pages/content/uploads/media/programme_book_1129.pdf#page=22)中的院楼外观。三层九枝参考[三星堆博物馆研究人员访谈](https://www.chinanews.com/gn/2024/07-23/10255975.shtml)。场景采用原创几何、程序化材质和游戏内实时渲染截图。AI 识印权重由项目内矢量笔迹训练脚本生成。

## Windows 主线声音

[Echo](../code/Assets/RealmOfInk/Combat/Resources/Echo) 目录的 15 个 WAV 和 OGG 文件来自五套 [CC0](https://creativecommons.org/publicdomain/zero/1.0/) 素材。仓库保留原文件字节，按游戏事件重命名。运行时使用 Unity 音频导入和播放，控制音量、声像、雨声循环和触发间隔。下表末列为 2026-12-16 访问 OpenGameArt 作品页时的收藏数。

| 作品与作者 | 文件用途 | 构建输入文件名 | 收藏 |
|---|---|---|---:|
| [RPG Sound Pack · artisticdude](https://opengameart.org/content/rpg-sound-pack) | 兽鸣和开门 | `rpg-sound-pack.zip` | 417 |
| [rain and thunders · kindland](https://opengameart.org/content/rain-and-thunders) | 雨声循环和雷声 | `Dark_Rainy_Night(ambience).ogg` | 149 |
| [Different Steps · TinyWorlds](https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud) | 石板和木板 | `5701.zip` | 106 |
| [Swishes Sound Pack · artisticdude](https://opengameart.org/content/swishes-sound-pack) | 起笔、施放和气流 | `swishes-sound-pack.zip` | 84 |
| [Sci-Fi Sounds · Kenney](https://opengameart.org/content/sci-fi-sounds) | 碎裂、低频冲击和护盾 | `sci-fi-sounds.zip` | 28 |

按表中名称放入同一目录，运行 `python tools/art/soundscape.py <素材目录> --check`。脚本校验五份下载文件的 SHA-256，逐字节比较导入素材和原件。移除 `--check` 可重新提取。[文件映射](../tools/art/soundscape.py)。

## 学院标识

东校园楼顶使用[中山大学计算机学院官网](https://cse.sysu.edu.cn/)的[院徽与中英文题字](https://cse.sysu.edu.cn/sites/default/files/computerscience.png)，用于课程场景中的建筑识别。标识权利归原权利人，独立于上述音频许可。
