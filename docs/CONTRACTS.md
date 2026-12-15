# 协作接口 v0.1

本版为可编译接口草案，团队共同确认后冻结。文件位于 code/Assets/RealmOfInk/Shared。变更通过 PR 说明调用方、迁移步骤和测试。

| 接口 | 提供 | 消费 | 契约 |
|---|---|---|---|
| ISpacePicker | 01 | 02 | 左下角像素；近裁剪面为射线起点；退化输入返回 false |
| IDrawFactory | 02 | 01、06 | 世界坐标笔画；调用方持有输入快照；返回实体、网格及碰撞体 |
| ICurveSampler | 02 | 01 | t∈[0,1]；世界坐标曲线点与切线 |
| IWorldVisual | 04 | 01 | From、Target、Progress、Origin；Progress 为 0 到 1 |
| IWorldEvents | 01 | 02、04、06 | 碰撞状态提交后更新 ActiveWorld，过渡完成时发送 WorldChanged |
| ILevelEvents | 01 | 06、场景组件 | GateOpened 包含在当前关卡内唯一的 gateId |
| ICombatEvents | 06 | 01 | BossDefeated 以 encounterId 区分战斗；每次战斗发出一次 |
| ILockTarget | 06 | 01 | 目标世界位置与可用状态 |
| IShadowProvider | 05 | 03 | 世界到阴影纹理齐次矩阵、深度方向、纹素尺寸与 Bias |
| IDebugModule | 各模块 | 技术面板 | 稳定 Id 与显示/隐藏接口 |

阴影坐标由 WorldToShadowTexture 产生，齐次除法后 xy 为左下角原点的 [0,1] 纹理坐标，z 为 [0,1] 深度。DepthDirection 显式区分近处为 0 或近处为 1。Bias 是归一化深度单位的正值；正向深度用 receiver-bias 与 stored 比较，反向深度用 receiver+bias 比较。05 负责图形 API、RT 翻转与 reversed-Z 转换，03 依契约采样。03/05 需要共同场景验证后确认该接口。

几何生成与实体行为分别由 02 和 06 提供，01 接入相机、采样与关卡事件。Stub 和 Demo 类型保留显式名称，正式模块接入时替换。

输入模式为 Gameplay、Drawing 和 Menu。提供角色控制的组件在 Gameplay 消费战斗输入，笔画采集在 Drawing 消费左键。相机和工作平面的冻结由模式切换方协调。

像素视口在左右及上下边界保留 0.001 像素的浮点舍入容差，以兼容 Camera 归一化视口往返转换；超出该容差的输入返回 false。
