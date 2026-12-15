# 康园归卷与空间实验室

`adventure.html` 为连续的网页旅程。01 的关卡流程将文脉探索、两界回廊、透视/正交拾取机关、红棉试炼和结算串联起来。章节门由各自的目标解锁，途中保存检查点；暂停、读档、战败重试及重新启程均有独立入口。三枚可选藏品用于探索。

`adventure-flow.mjs` 管理关卡与存档；`adventure-world.mjs` 显示场景和关节模型；`adventure.mjs` 绑定键鼠、触控、相机和界面。`combat-adapter.mjs` 根据已合入的 06 `Encounter.cs`（原提交 `88e5ac3`，yxtcfx）适配浏览器固定步长战斗，保留前摇、单次命中、蓄力、闪避、结界、元素和两阶段状态。七组测试对照 06 已提交的行为用例。Unity 模块保留原实现，浏览器和 Unity 分别验收。

操作：WASD 移动，Shift 疾行，右键拖动镜头，E 交互，R 两界切换，观测台中 P 切换投影。战斗中 J 挥笔、F 蓄力、空格闪避、Z 飞剑、X 结界、1–5 切换元素。Tab 手札，Esc 暂停。触控设备提供屏幕按钮。

校训的文字依据为[中山大学官方简介](https://www.sysu.edu.cn/xxg/zdjj1.htm)。旅程情节与空间为原创演绎。Three.js 提供网页绘制、材质与阴影；05 的自主阴影在光影实验室单独演示。

主场景《墨起康园》接入 01 的相机、空间机关、双世界通路和结算。角色与关卡使用集成占位。空间实验室可环绕标定台、切换透视与正交、比较屏幕投影并查看射线与工作平面的交点。

`space.mjs` 与 `courtyard-flow.mjs` 是浏览器的计算和流程实现。Three.js 提供光栅化。Unity 对应内核和适配代码位于 `code/`，两端分别运行测试。

```bash
npm ci
npm test
npm run build
```

发布工作流在 Pages 项目子路径下启动 Chromium，从进入庭院操作到通关和重玩。空间实验室另外检查两种投影、拾取、环绕、显示视锥和重置。

康园归卷的完整键鼠回归命令：

```bash
python tools/smoke_adventure_site.py --dist site/dist --browser '<Chrome executable>' --full
```

脚本通过真实移动、交互、投影拾取、战斗按键操作通关，输出实际截图和 JSON 结果至 `artifacts/adventure`。只读 `journey.snapshot()` 和 `journey.targets()` 用于观察状态及屏幕投影坐标。

05 新增 `shadow-lab.html` 光影实验室，自主生成并显示光源深度图、比较接收点深度；入口位于主菜单。运行与验证见 [05 模块说明](../code/Assets/RealmOfInk/Shadow/README.md)。网页原型已实测，Unity 尚未运行。
