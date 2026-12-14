# 几何生成

基础图元、Bezier、笔画识别、网格扫掠、法线与 UV、模型导入和查看。实现 Shared 中的 IDrawFactory 与 ICurveSampler。独立场景使用 GeometryLab，生成实体的行为通过 Combat 接入。

## 第一阶段演示

使用 Unity 6000.0.65f1 打开 code，按 docs/ENVIRONMENT.md 初始化 URP。打开 Assets/RealmOfInk/Scenes/GeometryLab.unity，点击 Play 后聚焦 Game 窗口。

- 默认或按 2 查看[庭院灰盒](../../../../demo/geometry/courtyard.png)。Courtyard.prefab 包含教学楼、院门、道路、树木和机关占位物。
- 按 1 查看[图元和曲线](../../../../demo/geometry/primitives.png)。选中 Cube，在 GeometryLabDemo 中调整 P1、P2 观察三次 Bézier 曲线，分别切换 Translate、Rotate、Scale 观察变换。
- GeometryLabSwitcher 通过场景路径和根对象名称绑定视图。保留 Main Camera、CourtyardCamera、Courtyard 和挂载 GeometryLabDemo 的 Cube。

曲线按 64 段采样，使用 LineRenderer 绘制。模型由 Unity 基础图元搭建，材质使用 URP Lit 和 Unlit。笔画网格、模型导入与网格查看留待第二阶段。
