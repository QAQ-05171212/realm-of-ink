# 几何生成

基础图元、Bezier、笔画识别、网格扫掠、法线与 UV、模型导入和查看。实现 Shared 中的 IDrawFactory 与 ICurveSampler。独立场景使用 GeometryLab，生成实体的行为通过 Combat 接入。

## GeometryLab 演示

使用 Unity 6000.0.65f1 打开 code，按 docs/ENVIRONMENT.md 初始化 URP。打开 Assets/RealmOfInk/Scenes/GeometryLab.unity，点击 Play 后聚焦 Game 窗口。

- 默认或按 2 查看[南校园庭院](../../../../demo/geometry/garden.png)。Courtyard.prefab 包含教学楼、院门、道路、树木和机关占位物。
- 按 1 查看[图元和曲线](../../../../demo/geometry/primitives.png)。选中 Cube，在 GeometryLabDemo 中调整 P1、P2 观察三次 Bézier 曲线，分别切换 Translate、Rotate、Scale 观察变换。
- GeometryLabSwitcher 通过场景路径和根对象名称绑定视图。保留 Main Camera、CourtyardCamera、Courtyard 和挂载 GeometryLabDemo 的 Cube。

曲线按 64 段采样，使用 LineRenderer 绘制。模型由 Unity 基础图元搭建，材质使用 URP Lit 和 Unlit。

### 手绘桥梁

按 3 后在 Game 中按住鼠标左键拖动，松开生成桥梁。R 恢复默认拱桥。绘制时通过正交相机将鼠标投影到 Y=0 平面，点间距至少 0.1 单位，短于 0.75 单位的笔迹保留原桥。建议画平缓的开放曲线，避免折返和自交。手绘时笔迹决定长度，急弯处会限制桥宽。可选中 ProceduralBridge/BridgeMesh 调整高度、宽度、厚度和细分。

### 木板纹理与 UV

按 3 进入绘桥模式，按 T 在木纹与纯色间切换。选中 ProceduralBridge/BridgeMesh，在 Bridge Timber 上修改 Plank Width。默认每块板沿中心线宽 0.4 个 Unity 单位。桥面、桥底和侧面 U 为三维中心线累计距离，V 为横截面距离。端面沿厚度和桥宽展开。每个纹理周期包含四块板。弯道内侧板缝收窄，外侧变宽。

### 南校园庭院

按 2 看庭院，H 在全景与主楼近景之间切换。近景使用独立的近裁剪距离避开院门。Courtyard.prefab 已包含生成网格。需要重建时将 tools/art/CampusBuilder.cs 临时复制到 Unity 工程 Assets/Editor 下，执行 Realm of Ink → Geometry → Rebuild Campus Details。该操作会更新同名网格和材质。机关占位为触发器，台阶与装饰为视觉模型。

### 山河笔导入与网格查看

Play 后聚焦 Game。4 展示完整山河笔，5 聚焦笔箍并默认显示青色三角形边。W、V、N 分别切换线框、黄色顶点、橙红色法线，也可点击面板复选框。左拖旋转，右拖平移，滚轮缩放，R 恢复全笔视角，再按 5 回到笔箍。统计来自 MeshFilter.sharedMesh。

源文件 demo/models/brush-study.obj 与同名 MTL 一起导入 Geometry/Resources/GeometryLab。Model Importer 启用 Read/Write 并导入原法线。查看器将五种材质的颜色用于 URP Lit。修改源模型时需同步替换导入副本，保留 .meta。

### 02 绘画工厂联调

在目标场景创建空对象 DrawFactory，挂载同名脚本。调用方用序列化的 MonoBehaviour 引用接收该组件，再通过 Shared 的 IDrawFactory 调用。01、06 可以各自在测试场景绑定同一个实现。工厂按传入的 DrawKind 生成实体，笔迹分类由调用方完成。

```csharp
[SerializeField] private MonoBehaviour factoryComponent;

// worldPoints 是按时间排序的世界坐标快照。
bool TrySpawn(DrawKind kind, IReadOnlyList<Vector3> worldPoints, out DrawEntity entity)
{
    entity = default;
    return factoryComponent is IDrawFactory factory &&
           factory.TryCreate(kind, worldPoints, out entity);
}
```

- 01 在 Drawing 模式下冻结相机与工作面，用 ISpacePicker.TryDrawPoint(pixel, out var point) 采集有效点，松开左键时传入 worldPoints.ToArray()。桥梁按 XZ 间距 0.1 去重，过滤后路径长度至少 0.75，建议从平缓开放曲线开始。成功后检查 MeshCollider.sharedMesh 与 entity.Mesh 一致，再停用并销毁旧桥。失败时保留旧桥。关卡卸载前由持有方清理。GeometryLab 按 3 时工厂挂在 ProceduralBridge，参数在子物体 BridgeMesh，重绘后重新选中它。
- 06 在 CombatLab.DrawInput 识别出直线或闭环后，将同一批像素投影为世界点，选择 Sword 或 Shield。两者为固定尺寸特效，直线首尾确定初始方向，结界以笔迹包围盒中心定位。交给 BindDrawing 后由 CombatLab 更新位置与生命周期。以下代码替换对应的直接 Fight.Cast 调用，不能重复扣费。桥独立交给 01。

```csharp
if (TrySpawn(kind, worldPoints, out var entity) && !BindDrawing(entity))
    Destroy(entity.Root);
```

集成时由 01 保证只有一个输入采集者，勿同时挂载 GeometryLab 的 BridgeDrawing 与 CombatLab 的绘画输入。在角色上验证过桥、桥两端落点、重复施放、技能结束及重开清理。06 当前 Encounter 在 XZ 平面独立推进，实际过桥高度与落地需要角色控制端接入。

### 4.5 中文几何实验室

在 Unity 编辑模式点击 Realm of Ink → Geometry → Sampling Lab，打开「几何实验室」。推荐窗口 820 × 740。三个页签共用 4 至 128 段选择，默认 32 段。前两页也可点击表格行，金色点标出 32 段及以下的采样位置。第三页可切换桥型、观察视图和复位视角。底部按钮复制 12 组 CSV，列名保留英文以兼容已有数据。无需 Play，无需修改场景。

### 第四阶段 4.1 与 4.2

编辑模式点击 Realm of Ink → Geometry → Sampling Lab。切换顶部实验，点顶部段数或表格行。灰线为 128 段参考折线，青线为当前折线。点击 「复制曲线与桥梁实验数据」 复制两组结果。[Unity 批处理数据](../../../../demo/geometry/sampling.csv) 中曲线的两个 Mesh 字段用 0 表示不适用。

窗口使用组件默认值，独立于场景 Inspector。每组按参数 t 均分 N 段，含两端共 N+1 点。在 t = k/4096（k 从 0 到 4096）处计算折线线性插值与解析位置的欧氏距离，取最大值，单位为 Unity 长度单位。该离散指标衡量同参数位置偏差，灰线只作视觉参考。

- 4.1 调用 GeometryLabDemo.Position，控制点依次为 (-4,0,0)、(-2,4,0)、(2,4,0)、(4,0,0)。32 到 64 段时误差从 0.00325528 降至 0.00081633。
- 4.2 用 ProceduralBridge.ResetPath 生成长 10、宽 2.6、厚 0.5、拱高 1.8 的直线拱桥。取每个截面桥面两顶点的中点，对照 (10t−5, 7.2t(1−t), 0)。二次函数在每段中点偏差最大，为 1.8/N²。四条面带每个截面共 8 个顶点，两端另加 8 个，合计 8N+16 个顶点、8N+4 个三角形。32 到 64 段时三角形从 260 增至 516，误差约降至四分之一。结论限于默认桥面中心线，未测帧率或手绘路径。

可用 Unity 批处理参数 `-executeMethod RealmOfInk.Geometry.GeometryExperiments.Verify` 复查档位、误差递减、桥梁计数与理论误差。

### 4.3 桥梁法线、三角面与 UV

编辑模式打开 Realm of Ink → Geometry → Sampling Lab → 4.3 网格验证。选直拱桥或 S 形弯桥，再选 4、8、16、32、64、128 段。直拱桥使用默认桥，S 形弯桥 将 41 个点 (i/4−5, 0, sin(iπ/20)) 传给 SetStroke，i 从 0 到 40。两者均为临时生成的局部空间网格，不读取场景中的鼠标笔迹。

| 视图 | 观察方法 |
|---|---|
| 实体 | 拖动水平滑块旋转，俯仰角 调成负数看桥底 |
| 线框 | 青色线框显示所有三角形，比较 4 和 32 段 |
| 顶点 | 黄色标记顶点位置，硬边处多个顶点投影重合 |
| 法线 | 橙线从顶点沿法线向外延伸，显示长度归一化。线框、点和法线均可透视背面 |
| 棋盘格 | 用重心坐标插值真实 UV，每格 0.25 UV 单位。俯仰角调至 90° 对比弯道内外侧格宽 |
| UV 展开 | 按桥面、正侧面、桥底、负侧面、起点端面、终点端面 分开查看原始 UV 三角形。各面分别等比缩放以适应窗口，避免重复贴图的 UV 重叠遮挡 |

窗口下方统计整座桥。点击 「复制网格检测数据」 复制全部记录。[批处理结果](../../../../demo/geometry/bridge-audit.csv) 各列含义如下。

- bad_index_faces 统计任一索引超出 [0, vertexCount) 的三角形，该面跳过后续检查。
- degenerate_faces 和 invalid_uv_faces 分别检查空间叉积模、UV 行列式绝对值（均为两倍面积），要求大于 1e-7。UV 缺失也计入异常。
- invalid_normals 统计缺失或长度与 1 相差超过 1e-4 的法线。inward_normals 要求各顶点法线与预期外向量点积为正。桥面和底面用上下方向，两侧用横截面宽度方向，端面用端点远离相邻截面的方向。
- winding_conflicts 统计非退化三角形中叉积与任一顶点法线点积不为正的面。方向判断依赖 ProceduralBridge 的每截面 8 顶点及端盖布局。
- PASS 表示上述计数均为零。棋盘格用于人工观察拉伸，PASS 不保证无拉伸、重叠或自交。

4.1 的 Verify 入口同时验证 12 组网格、S 形 32 段的预览非空，并在独立数组副本中注入错误验证检测器。预览使用 CPU 正交投影，不修改游戏材质。

### 4.4 建模技术与来源

[建模说明](../../../../docs/GEOMETRY_MODELING.md)包括怀士堂组合建模、桥梁扫掠、山河笔导出和 Unity 导入检查。[来源台账](../../../../docs/ASSET_LICENSES.md#geometry-02)区分项目生成资源、参考资料、内建图元与系统字体。

### 4.6 演示与交付

[视频、13 张实验截图、数据与逐步复现](../../../../demo/geometry/README.md)。视频采用实验窗口截图与既有项目画面剪辑。

### 5.1–5.4 怀士堂精细版预览

打开 GeometryLab，Play 后聚焦 Game，按 2 看庭院，H 切换主楼近景。再次按 H 返回。5.5 起只显示精细版。仅在此场景中由 GeometryLabSwitcher 为 Courtyard/HuaishiHall 添加 HallPreview，切换 MeshFilter 和材质，不保存到预制体，不替换碰撞。原版重建菜单不会生成精细版。

[正面](../../../../demo/geometry/huaishi-front.png) · [斜视](../../../../demo/geometry/huaishi-angle.png) · [门廊](../../../../demo/geometry/huaishi-detail.png) · [建模说明](../../../../docs/GEOMETRY_MODELING.md#hall-detail)

### 5.5 岭南庭院

[全景](../../../../demo/geometry/garden.png) · [中轴](../../../../demo/geometry/avenue.png) · [墙边](../../../../demo/geometry/gardenSide.png) · [主楼](../../../../demo/geometry/hallgarden.png)

GeometryLab 进入 Play 后按 2，再按 H 看怀士堂。中轴机位可在 Play 的全景状态选中 CourtyardCamera，临时设置 Position (0, 1.3, -7.6)、Rotation (0, 0, 0)、Field of View 58、Near 0.05。停止 Play 还原。

CampusLandscape 以种子 5502 生成分叉榕树、棕榈、花床、草坪、铺地、花窗与灯饰。合并为 Courtyard 下的「岭南庭院」，按颜色分 14 个子网格，不新增碰撞。仅隐藏原 BanyanCanopy 渲染器，不改写预制体。

### 5.6 MainGame 主楼与南庭花木

打开 Assets/RealmOfInk/Scenes/MainGame.unity，Play 后点击 Game。HallPreview 在 MainGame 加载时安装精细版主楼，CampusLandscape 只创建院门格窗和檐饰、两株棕榈及楼前灌木。层级中可见 Courtyard/南庭花木。没有铺设连续石路、草坪，保留原榕树、碰撞和河道。GeometryLab 仍使用完整景观。无需执行 Art 菜单或手动挂脚本。

先按 W 检查无桥拦截，按 B 从一侧金环拖到对侧金环，松开后沿桥过河。靠近金印按 E，按 R 切换水墨并开门。进门后靠近主楼，右键拖动和滚轮调整镜头。正式角色与战斗从 Combat/CombatJourney.unity 单独启动，F8 自动演示。

[绘桥](../../../../demo/geometry/main-pads.png) · [成桥](../../../../demo/geometry/main-cross.png) · [固定机位现实](../../../../demo/geometry/main-real.png) · [固定机位画境](../../../../demo/geometry/main-ink.png)
