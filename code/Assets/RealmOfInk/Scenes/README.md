# 场景

使用 Unity 菜单 Realm of Ink → Create Missing Project Assets 生成 MainGame 与 SpaceLab。工具只创建缺失场景，已有场景继续保留；Unity 保存的场景、资源元数据与 Packages/packages-lock.json 一起提交。

MainGame 由 `CourtyardTrialDriver` 连接角色占位、相机、机关、院门与结算。SpaceLab 提供投影模式切换、空间拾取与 Unity 射线方向对照。旧版已生成的场景可按 `ProjectBootstrap.CreateScene` 的引用绑定添加试运行组件。
