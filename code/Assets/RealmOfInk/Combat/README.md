# 红棉试炼 · 06 计算机动画、物理模拟与动作战斗

[独立场景](CombatLab.unity) · [实机录像](../../../../demo/combat/CombatLab.mp4) · [实验记录](../../../../demo/combat/README.md) · [答辩章节](../../../../demo/combat/Combat06-Defense.pptx)

![红棉试炼实机画面](../../../../demo/combat/court.jpg)

## 先运行集成版

打开 [CombatJourney.unity](CombatJourney.unity) 作为唯一初始场景，点击 Play 后按 **F8** 可自动演示到结算。手动模式下按 **B**，按住鼠标左键连接两岸金环，松开生成桥梁，Esc 取消。按 W 过桥，靠近金印按 E，按 R 开门后走到青色圆台。战斗操作见下表。胜负画面可按回车返回庭院，或按 T 直接重试战斗。

[集成验证与操作说明](../../../../demo/combat/integration/README.md) · [战斗到结算实录](../../../../demo/combat/integration/CombatJourney.mp4) · [离线演示页](../../../../demo/combat/integration/index.html)

## 单独运行 CombatLab

1. 用 Unity Hub 打开仓库的 `code/`。仓库指定 Unity 6000.0.65f1、URP 17.0.4，保留旧版 Input Manager。实测版本差异见下文。
2. 打开 `Assets/RealmOfInk/Combat/CombatLab.unity`，点击 Play，聚焦 Game 窗口。模型、关节、场地和界面在运行时生成。无需修改 MainGame 或 Build Settings。
3. 按 **B** 让自动输入完成一次挑战，按 **T** 重新手动挑战。按 **C** 看判定范围。按 **V** 进入独立插值实验，**M** 停在中点，空格暂停或继续，**V** 返回。实验期间战斗暂停。

| 输入 | 实际效果 |
|---|---|
| WASD、Q、右键拖动 | 移动，切换锁定，解锁后转动视角。默认锁定镇灵兽 |
| 左键、按住再松开 F | 轻击、消耗 30 体力重击，蓄满 1.2 秒自动释放 |
| 空格 | 消耗 24 体力闪避，前 0.31 秒无敌，可挣脱缠绕。无方向时后撤 |
| E、左键拖画 | 暂停角色移动，直线发射飞剑，闭环展开结界。再次按 E 取消。敌人仍可行动 |
| Z、X | 直接试用飞剑或结界，分别消耗 22、30 灵力 |
| 1 至 5 | 金穿甲、木破甲 4 秒、水减慢追踪 3 秒、火对生灵造成 1.65 倍伤害、土结界可挡两次 |
| Esc | 离开插值或绘画模式。独立 Windows 版在战斗界面按此键退出 |

**镇山**阶段先用木系破甲。地震以镇灵兽为圆心，红圈标出落点，金色扩圈提示剩余时间。靠近时可用结界抵挡。在 **180 / 360** 血量处进入 **生灵** 阶段，转场保护持续 1.35 秒。藤蔓会记住预警开始时的位置，走出红圈或闪避后换火系反击。气血耗尽会倒地，胜利出现“万象归元”，两种结果均可按 T 重开。

## 算法与分工

- [CombatRig.cs](CombatRig.cs) 创建躯干、肩、腕、笔及镇灵兽头部和四肢。局部旋转随动作改变，世界矩阵满足 `M_child = M_parent × T × R × S`。刚性分段模型使用 Unity Transform 传播层次变换。没有使用 Animator、动画片段或线性混合蒙皮。
- [Motion.cs](Motion.cs) 自行计算最短弧 SLERP。归一化端点后，点积为负时翻转终点。设 θ 为校正后点积的反余弦，权重分别为 sin((1−t)θ)/sinθ 和 sin(tθ)/sinθ。点积大于等于 0.9995 时用归一化线性插值避免小分母。分段关键帧控制起势、峰值和收招，姿态间按 1−exp(−22Δt) 融合。Unity 的 Quaternion.Slerp 仅作为测试参照。
- [Encounter.cs](Encounter.cs) 以 60 Hz 固定步长驱动角色和 Boss 状态机。移动、后撤、击退衰减、边界约束和角色分离均在 XZ 平面求解。半径之和的平方与圆心距平方比较，飞剑沿上一位置至当前位置的线段做扫掠。近战每次挥击至多扣一次血，体力与灵力各自恢复。未用 Rigidbody、PhysX 碰撞回调判伤。
- [CombatLab.cs](CombatLab.cs) 管理输入、绘画实体、相机、自动演示和实验对象。绘画试验按首尾距离与路径长度之比识别直线和闭环，仅供本场景验证行为。Unity 负责向量与四元数基础运算、Transform、渲染和 IMGUI。场地和角色由 [Studio.cs](Studio.cs) 与 CombatRig 生成，[Pigment.shader](Pigment.shader) 只用于本场景的简化着色。

## 联调入口

- 01 可订阅 `ICombatEvents.BossDefeated`，默认标识 `kapok-court`，每次胜利一次。失败不会触发。取 `guardian` 的 `ILockTarget.WorldPosition` 和 `IsAvailable`，通过 `IDebugModule.SetVisible` 切换碰撞圈。战斗数据在 `Fight`，`Fight.Damaged` 参数为目标是否为 Boss、实际扣血、元素。重开会替换 Fight，跨局订阅通关请挂在 CombatLab 上。
- 02 生成 Sword/Shield 后可调用 `BindDrawing(DrawEntity)`。成功时由 06 接管 Root 的移动与销毁并关闭传入的碰撞体，使用统一判定。失败时仍由调用者持有。桥梁不由此处接管。
- [CombatJourney](Integration/CombatJourney.cs) 叠加加载 MainGame，读取 01 的庭院状态和角色锚点，收到开门事件且抵达出口才启用战斗。复用 MainGame 中的 02 庭院和手绘桥，正式角色跟随桥面高度。自动演示用两岸落点生成直桥。庭院和战斗分时使用各自相机。直接打开 MainGame 保留原流程。
- 集成版的 `SubmitStroke` 交给 01 投影和 02 工厂，成功后通过 `BindDrawing` 接管实体。结算由宿主订阅通关事件，检查关卡、阶段和死亡状态后显示统计并转发 `Cleared`。手动复用角色时先调用一次 `Build(Studio)`，逐帧调用 `Animate`，销毁时释放 Studio。根节点保持单位缩放。

## 测试与构建

从仓库根目录执行以下 PowerShell 命令，先令环境变量 UNITY_EDITOR 指向 Unity.exe。也可在 Test Runner 的 EditMode 下运行 RealmOfInk.Combat.Tests。

```powershell
$project = (Resolve-Path code).Path
& $env:UNITY_EDITOR -batchmode -nographics -projectPath $project -runTests -testPlatform EditMode -assemblyNames RealmOfInk.Combat.Tests -testResults "$PWD/combat-tests.xml" -logFile "$PWD/combat-tests.log" | Out-Host
& $env:UNITY_EDITOR -batchmode -quit -projectPath $project -buildTarget Win64 -executeMethod RealmOfInk.Combat.Editor.CombatAssets.Windows -logFile "$PWD/combat-build.log" | Out-Host
& "$project/Build/CombatLab.exe" -combatSmoke -logFile "$PWD/combat-smoke.log" | Out-Host
```

上述命令只构建 CombatLab。普通双击进入手动模式，`-combatSmoke` 使用与 B 键相同的输入，胜利退出码 0，失败退出码 1。菜单 **Realm of Ink / Combat / Create missing lab assets** 只补缺失资源。

以下命令单独构建集成版，包含 CombatJourney 和 MainGame，不改项目默认场景列表。

```powershell
$project = (Resolve-Path code).Path
& $env:UNITY_EDITOR -batchmode -projectPath $project -runTests -testPlatform PlayMode -assemblyNames RealmOfInk.Combat.PlayMode -testResults "$PWD/journey-play.xml" -logFile "$PWD/journey-play.log" | Out-Host
& $env:UNITY_EDITOR -batchmode -quit -projectPath $project -buildTarget Win64 -executeMethod RealmOfInk.Combat.Editor.JourneyAssets.Windows -logFile "$PWD/journey-build.log" | Out-Host
& "$project/JourneyBuild/CombatJourney.exe" -journeySmoke -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-d3d11 -logFile "$PWD/journey-smoke.log" | Out-Host
```

本机在工程副本中用 Unity 6000.3.15f1、URP 17.3.0、Test Framework 1.6.0 验证。没有提交副本的版本升级、共享设置、包锁或其他模块的资源。仓库指定版本仍需团队复测。
