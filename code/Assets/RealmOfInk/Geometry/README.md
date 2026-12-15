# 几何生成

基础图元、Bezier、笔画识别、网格扫掠、法线与 UV、模型导入和查看。实现 Shared 中的 IDrawFactory 与 ICurveSampler。独立场景使用 GeometryLab，生成实体的行为通过 Combat 接入。

## GeometryLab 演示

使用 Unity 6000.0.65f1 打开 code，按 docs/ENVIRONMENT.md 初始化 URP。打开 Assets/RealmOfInk/Scenes/GeometryLab.unity，点击 Play 后聚焦 Game 窗口。

- 默认或按 2 查看[南校园庭院](../../../../demo/geometry/campus.png)。Courtyard.prefab 包含教学楼、院门、道路、树木和机关占位物。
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
