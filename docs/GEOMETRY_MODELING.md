# 山河入墨 · 02 建模技术与模型来源

适用版本为 Unity 6000.0.65f1。本文覆盖 Geometry 模块，按“如何生成、如何检查、如何复现”组织。资源归属见[来源台账](ASSET_LICENSES.md#geometry-02)，运行记录见[项目状态](STATUS.md)。

| 要展示的技术 | 在 GeometryLab 中操作 | 已有项目画面 |
|---|---|---|
| 图元、曲线、变换 | Play 后点 Game，按 1，选 Cube 调整 P1、P2 | [图元与曲线](../demo/geometry/primitives.png) |
| 组合建模 | 按 2，按 H 切换庭院与主楼 | [全景](../demo/geometry/campus.png) · [怀士堂](../demo/geometry/huaishi.png) |
| 扫掠建模 | 按 3，左拖绘桥，T 切换木纹，R 复位 | [直桥](../demo/geometry/timber.png) · [弯桥](../demo/geometry/timber-curve.png) |
| OBJ 导入与网格查看 | 按 4 看全笔，按 5 看笔箍，W、V、N 切换叠加层 | [实体](../demo/geometry/brush.png) · [线框](../demo/geometry/wire.png) · [法线](../demo/geometry/normals.png) |

场景位于 [GeometryLab.unity](../code/Assets/RealmOfInk/Scenes/GeometryLab.unity)。编辑模式下另可点击 Realm of Ink → Geometry → Sampling Lab 运行[三个定量实验](../code/Assets/RealmOfInk/Geometry/README.md)。实验窗口用固定样本，场景中的鼠标笔迹不会改变实验数据。

## 1　从图元到怀士堂

[GeometryLabDemo](../code/Assets/RealmOfInk/Geometry/GeometryLabDemo.cs) 用 LineRenderer 连接直线端点和三次贝塞尔采样点。曲线位置为 B(t) = (1−t)³P₀ + 3(1−t)²tP₁ + 3(1−t)t²P₂ + t³P₃。曲线以世界坐标绘制，Cube 则基于初始位置、朝向和尺寸更新平移、旋转、缩放。可分别关闭三个开关，观察局部变换与固定世界坐标的区别。

![怀士堂项目存档画面](../demo/geometry/huaishi.png)

[CampusBuilder](../tools/art/CampusBuilder.cs) 以 1 单位约 1 米设计。双山墙、中央柱廊和两侧低翼用于保留建筑轮廓，尺寸按庭院通行与镜头调整，不能据此推算实楼尺寸。

1. 从 Courtyard 预制体的 MainRoad 和 Tree_01/Crown 取得方块与球体网格。用 TRS 矩阵把局部顶点依次缩放、旋转、平移到模型空间，以方块组成墙体、梁柱、屋面，以球体组成树冠。树冠布局使用随机种子 28。
2. 按材质分组，先合并同材质的实例，再保留各组为独立子网格。这样仍能分别给砖、瓦、石材和木构赋色。法线和 UV 来自图元，合并后保留这些通道。这里没有为整个建筑重新展开独占 UV 图集。
3. 将主楼、庭院装饰和树木分别写入 Mesh 资产，由 [Courtyard.prefab](../code/Assets/RealmOfInk/Geometry/Prefabs/Courtyard.prefab) 引用。

| 已保存的网格 | 子网格 | 顶点 | 三角形 |
|---|---:|---:|---:|
| [HuaishiHall](../code/Assets/RealmOfInk/Geometry/Prefabs/HuaishiHall.asset) | 11 | 19,336 | 13,752 |
| [GardenStonework](../code/Assets/RealmOfInk/Geometry/Prefabs/GardenStonework.asset) | 5 | 5,616 | 2,808 |
| [BanyanCanopy](../code/Assets/RealmOfInk/Geometry/Prefabs/BanyanCanopy.asset) | 3 | 12,936 | 18,720 |
| 三项合计 | 19 | 37,888 | 35,280 |

统计读取各资产的 m_VertexCount，并将三角形子网格的 indexCount 求和后除以 3。合计仅覆盖这三份资产，不代表整场景渲染量。

**重建会写回资源。** 常规演示直接使用已有预制体。需要复现生成过程时，在工程副本中把 CampusBuilder.cs 放入 Assets/Editor，退出 Play 后执行 Realm of Ink → Geometry → Rebuild Campus Details。检查 Console 的 CampusBake 输出并核对上述三项。脚本依赖现有预制体层级，保存时会改写预制体、网格和材质。

## 2　从笔迹到三维桥梁

[BridgeDrawing](../code/Assets/RealmOfInk/Geometry/BridgeDrawing.cs) 采集实验场景输入。[ProceduralBridge](../code/Assets/RealmOfInk/Geometry/ProceduralBridge.cs) 的 SetStroke 将世界点转换到局部空间，按 XZ 平面距离 0.1 过滤密集点，拒绝少于两点或总长不足 0.75 的笔迹。按累计距离重采样后，用权重 1∶2∶1 平滑四轮，固定首尾落点。手绘路径与 4.1 的三次贝塞尔曲线是两条独立的计算路径。

- **拱形中心线**　对第 i 个截面取 t = i/N，在路径点上增加高度 4ht(1−t)。两端增量为零，中心增量为 h。
- **横截面**　用相邻路径点差估算切向，切向与向上向量叉乘并归一化得到横向。分别向两侧偏移半宽，再向下偏移厚度。急弯处按相邻横向变化限制全桥半宽，减少内侧折返风险。
- **连接与碰撞**　桥面、桥底和两侧各占一条面带。硬边处分开顶点，面带内部共享顶点。连接四边形时拆成两片三角形，另封两端。重算法线、切线和包围盒后，将同一份 Mesh 交给 MeshFilter 和 MeshCollider。
- **木纹与 UV**　U 沿三维中心线累计距离，V 取桥宽或厚度，端面独立展开。[BridgeTimber](../code/Assets/RealmOfInk/Geometry/BridgeTimber.cs) 每周期生成四块木板，默认板宽 0.4。弯道内外侧共用中心线里程，因此外侧格子可能更宽。UV 面积非零仍可能有拉伸。

默认直桥长 10、宽 2.6、厚 0.5、拱高 1.8。每截面 8 个顶点，两端再加 8 个，故 V = 8N + 16。每段四面各两片三角形，两端再加四片，故 F = 8N + 4。32 段得到 272 个顶点、260 个三角形。64 段得到 528 个顶点、516 个三角形，中心线最大偏差从 0.00175786 降至 0.00043952。

[采样实验](../demo/geometry/sampling.csv)按 4097 个同参数位置比较。[网格检测](../demo/geometry/bridge-audit.csv)覆盖直桥和固定 S 形笔迹各六档，索引、退化面、法线长度、法线朝向、绕序、UV 面积六项均通过。该结果仅适用于这批样本，不能据此判断任意笔迹无自交或推断帧率。

## 3　山河笔的旋转建模与 OBJ 导入

![山河笔已有模型预览](../demo/models/brush-study.png)

[生成器](../tools/art/brush_study.py)沿 +Y 布置 27 圈不同半径的剖面，每圈 32 点。笔尖附近增加轻微横向弯曲，笔毫半径叠加周期性起伏。模型高度 0.741 米，笔尖端面位于 Y = 0。每对相邻环连接 32 个四边形，首尾各加一个中心点，用扇形三角面封口。

| 项目 | 计算与核验 |
|---|---|
| 位置 | 27 × 32 + 2 = 866 |
| 三角形 | 26 × 32 × 2 + 2 × 32 = 1,728 |
| 法线 | 将相邻面未归一化的叉积累加后归一化，OBJ 有 866 条 vn |
| UV | 环上 U 从 0 到 1，V 取相对高度，端盖用圆形映射。27 × 33 + 2 × 33 = 957 条 vt |
| 材质 | Bristle、Lacquer、Bronze、Vermilion、Jade 共五种 |

**为什么 Unity 显示 957 个顶点？** OBJ 允许位置、纹理坐标和法线分别索引。环的首尾空间位置重合，但 U 分别取 0 和 1，端盖和侧面也需要不同的 UV。逐面统计文件中的位置/UV/法线索引组合，共 957 种，与已有 Unity 导入记录一致。三角形数仍为 1,728。

### 复现导出与检查

在仓库根目录用 macOS 终端运行。输出到临时目录，保留现有文件。

```bash
out=$(mktemp -d)
python3 tools/art/brush_study.py --segments 32 --length 0.741 --output "$out/brush-study.obj"
for ext in obj mtl; do
  cmp "$out/brush-study.$ext" "demo/models/brush-study.$ext" &&
  cmp "$out/brush-study.$ext" "code/Assets/RealmOfInk/Geometry/Resources/GeometryLab/brush-study.$ext" &&
  echo "$ext 一致"
done
```

生成器检查非退化面、每条无向边出现两次及有向体积为正。本次重导出与[展示副本](../demo/models)和[导入副本](../code/Assets/RealmOfInk/Geometry/Resources/GeometryLab)的 OBJ、MTL 分别逐字节一致。

在 Unity 的 Project 中选中 Geometry/Resources/GeometryLab/brush-study.obj。查看 Model 页的 Scale Factor 为 1、Read/Write 已开启、Normals 为 Import。保留原有 .meta。[BrushViewer](../code/Assets/RealmOfInk/Geometry/BrushViewer.cs) 从 Resources 加载模型，读取 MeshFilter.sharedMesh，以导入材质颜色建立 URP Lit 显示材质。进入 GeometryLab 按 5，核对 957 个渲染顶点、1,728 个三角形、5 个子网格、957 个 UV。左拖旋转、右拖平移、滚轮缩放，按 R 复位。

以上导入结果引用已有 Play 记录。本次重新核查了磁盘文件、导入配置和生成脚本，未重新导入模型或重建庭院。

<a id="hall-detail"></a>
## 4　怀士堂精细版预览（5.1–5.4）

[原版存档](../demo/geometry/huaishi.png) · [新版正面](../demo/geometry/huaishi-front.png) · [屋顶与侧窗](../demo/geometry/huaishi-angle.png) · [门廊细节](../demo/geometry/huaishi-detail.png)

依据组员提供的正面、斜视和构件照片估算外观，采用原庭院的局部坐标与入口位置。保留双山墙、中央退廊和低翼关系。侧窗排列、背面和装饰比例为简化推定，未进行实地测绘。室内及周边植被不在本轮范围内。

| 阶段 | 实现 |
|---|---|
| 5.1 主体 | 顺时针凸剖面沿 Z 挤出，三角山墙直接连接屋坡，部分窗台与柱础增加前缘倒角 |
| 5.2 材质 | 按主法线轴投影 UV，固定种子生成四张 256² 纹理，分别表现错缝砖、石块、木纹及绿釉花砖 |
| 5.3 屋面 | 半圆截面分六段，沿坡面扫掠为筒瓦，檐口加瓦当及封边，塔楼顶部加分段脊饰 |
| 5.4 门窗 | 前墙分块留出窗位，玻璃后退，砖券按极角分段，增加分格窗、侧窗、门扇、拉手、柱头及斜扶壁 |

[基础几何](../code/Assets/RealmOfInk/Geometry/HallGeometry.cs)与[立面布局](../code/Assets/RealmOfInk/Geometry/HallFacade.cs)在进入实验场景时生成一份网格。[预览组件](../code/Assets/RealmOfInk/Geometry/HallPreview.cs)保存旧网格及材质引用，仅在销毁时恢复原引用，5.5 已移除新旧版本切换。面间拆点保留硬边，端盖使用独立三角形，顶点数高于共享顶点方案。原版 19,336 顶点、13,752 三角形，新版 59,640 顶点、25,992 三角形，均为 11 个子网格。后续集成前应核对顶点开销、场景光照和水墨效果。
