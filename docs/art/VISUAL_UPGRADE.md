# 康园山海视觉升级

本轮以可游玩的校园山海画境为交付对象。怀士堂双塔、柱廊、红砖绿瓦与榕树构成现实空间；原创应龙、文鳐和层叠山峰构成山海画境。建筑比例按关卡调整，属于艺术演绎。山海经形象依据古籍描述原创建模，传统文化条目注明出处。

## 本轮验收

- 建模从几何生成、程序化材质、环境、角色外观与界面拆分，保留既有空间拾取、存档、章节门和 06 战斗适配。
- 怀士堂具有双塔、连续柱廊、拱窗、曲面屋顶、瓦垄和石栏；异兽具有连续曲面躯干、鳞片、角、须和翼；植被具有枝干、气根和叶簇。
- 同一游戏场景具有纵深山景、水面、雾、动态飞行生物和两界视觉转换。进入游戏、物件交互及战斗均使用实际三维画面。
- 增加可阅读的校园、山海经与传统工艺内容，区分史实和游戏创作。界面提供画质与拍照操作。
- 导出可复用的米制模型，记录法线、UV、材质与实际几何统计。Unity 接入保留原场景和碰撞逻辑。
- 浏览器实际检查画面，执行完整键鼠流程、存档、失败重试与重玩回归。记录实际运行环境与结果。

## 实现边界

本轮美术生成器与浏览器渲染使用 Three.js。课程 03、04、05 的 Unity 自主光照、水墨与阴影实现继续保留，各自按 Unity 验收流程验证。网页画面与 Unity 的渲染结果分别记录。

## 建模与场景

`site/art/geometry.mjs` 提供曲线扫掠、曲面屋顶、拱形轮廓及材质批合并。`campus.mjs` 建立建筑、亭、灯与榕树；`creatures.mjs` 建立应龙、文鳐、学子和镇灵兽。生成器采用固定随机种子，输出位置、UV 和法线。瓦片、鳞片与叶簇使用实例化，静态部分按材质合并。

`materials.mjs` 原创生成砖、石、木、琉璃、鳞甲与织物的颜色和切线空间法线贴图，并生成带透明轮廓的叶簇。共 15 张 512 × 512 PNG，无外部模型或摄影贴图。宣纸颗粒与墨色轮廓在网页后处理阶段计算。

`environment.mjs` 建立渐变天空、层叠山峰、谷雾、水庭、莲叶与浮动微粒。应龙有呼吸般的浮动与双翼运动，文鳐按曲线路径飞行。现实材质使用 Three.js 标准光照、环境反射及阴影；入画时从玩家所在画面区域展开墨色遮罩。

`adventure-world.mjs` 将美术层接入原有章节坐标和相机遮挡查询。`adventure-flow.mjs` 的章节门、存档、安全切换与 `combat-adapter.mjs` 的 06 战斗规则继续驱动游戏。新增图志通过收集、入画和关卡推进解锁，C 阅读，F6 留影。

| OBJ 资源 | 顶点 | 三角面 |
|---|---:|---:|
| HuaishiHall | 56,939 | 57,105 |
| Yinglong | 42,130 | 50,658 |
| Wenyao | 3,975 | 3,146 |
| Banyan | 5,248 | 6,662 |
| Pavilion | 4,696 | 7,172 |
| Scholar | 58,505 | 91,869 |
| ComputerScience | 24,144 | 12,072 |
| Guardian | 19,919 | 19,488 |

表中统计针对交付 OBJ。导出时展开实例、合并同材质、焊接一致的顶点属性，再以六位小数输出。网页模型保留独立节点与实例，包含文字牌匾，因此顶点数和部分三角面统计不同。所有资源采用米制、Y 轴向上。角色 OBJ 为静态姿态资源；网页动作由节点层级与运行时代码驱动。

## 查看与复现

- [开始游戏](https://yytbit.github.io/realm-of-ink/)，选择流畅、均衡或精致画质。流畅档使用简化漫反射、减少屋瓦细节与远处建筑显示；均衡和精致保留法线映射、环境反射、动态阴影与辉光。
- [三维造物馆](https://yytbit.github.io/realm-of-ink/atelier.html)中可旋转、缩放、查看网格并导出 GLB。导出后使用 GLTFLoader 在内存中重新导入，核对三角面和有限数值，再提供下载。
- Unity 模型位于 `code/Assets/RealmOfInk/Art/Kangleyuan`。打开 `code/`，运行 `Realm of Ink > Art > Prepare Kangleyuan Materials`，设置 URP 材质、法线贴图及叶片裁切。
- `Create Kangleyuan Art Scene` 通过 Editor API 生成独立展示场景，已有场景保留。打开生成的 KangleyuanArt 后，右键环绕、滚轮缩放。
- `Add Backdrop to Current MainGame` 在当前 MainGame 中添加建筑与异兽背景，通过 Undo 可撤销；保存后用 CombatJourney 检查绘桥、切换、战斗和返回庭院。新增背景不生成碰撞体。

```powershell
cd site
npm ci
npm test
npm run build
cd ..
node site/art/export-models.mjs --output artifacts/art-model-check
python tools/verify_art_assets.py --reproduce artifacts/art-model-check
python tools/smoke_art_site.py --dist site/dist --browser '<Chrome executable>'
python tools/smoke_adventure_site.py --dist site/dist --browser '<Chrome executable>' --full
```

如需重新烘焙程序化 PNG，在 `smoke_art_site.py` 后增加 `--textures code/Assets/RealmOfInk/Art/Kangleyuan/Textures`，然后执行 `node site/art/export-models.mjs`。生成源位于仓库，输出路径限制在当前仓库内。

## 实际验证

Windows 上 36 项 Node 测试通过，覆盖原空间、流程和战斗规则，并检查资产数值、法线、曲面朝向、UV、尺度与图志解锁。七件 OBJ 的索引、三角面、法线、UV、包围盒、文件哈希和重复导出一致性通过独立 Python 检查。

Chrome 已通过实际键鼠完整关卡回归，覆盖读档、错误铜印次序、两界回廊、两种投影拾取、暂停、战败重试、两阶段胜利、出口结算、重新启程和手机布局。造物馆、网格模式、GLB 导出与回读、图志、三档画质及真实画面留影分别通过浏览器检查。实际截图与结果见 [demo/art](../../demo/art/README.md)。

新增 Art 运行时代码与现有 Shared、空间、几何、战斗、集成及 NPR 状态组件通过 Unity 6000.0.65 管理引用的独立 C# API 编译；全工程 62 个 C# 文件通过语法检查。本机没有 Unity Editor，本轮 Editor 工具执行、OBJ 的 Unity 实际导入、URP 画面、04 透明叶片处理及正式游戏构建由指定版本的 Unity 回归验收。

## 文化依据

- [怀士堂建筑说明](https://wgb.sysu.edu.cn/article/194)，中山大学文献与文化遗产管理部。
- [校园建筑导学](https://gp.sysu.edu.cn/article/3941)，中山大学地理科学与规划学院。
- [中山大学校训介绍](https://www.sysu.edu.cn/xxg/zdjj1.htm)。
- [《山海经·大荒东经》及注释](https://zh.wikisource.org/zh-hans/山海經/大荒東經)，应龙的叙事及有翼形象线索。
- [《山海经·西山经》](https://zh.wikisource.org/zh-hans/西山經)，文鳐的鱼身鸟翼、白首赤喙等形象线索。

图志区分古籍、校园建筑依据和游戏创作。建筑尺度、青玉金骨的应龙外形、鱼群路线、幻想园林、学子和红棉镇灵兽均为本项目的艺术演绎。
