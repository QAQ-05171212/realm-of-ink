# 主场景与空间实验室

主场景《墨起康园》接入 01 的相机、空间机关、双世界通路和结算。角色与关卡使用集成占位。空间实验室可环绕标定台、切换透视与正交、比较屏幕投影并查看射线与工作平面的交点。

`space.mjs` 与 `courtyard-flow.mjs` 是浏览器的计算和流程实现。Three.js 提供光栅化。Unity 对应内核和适配代码位于 `code/`，两端分别运行测试。

```bash
npm ci
npm test
npm run build
```

发布工作流在 Pages 项目子路径下启动 Chromium，从进入庭院操作到通关和重玩。空间实验室另外检查两种投影、拾取、环绕、显示视锥和重置。

05 新增 `shadow-lab.html` 光影实验室，自主生成并显示光源深度图、比较接收点深度；入口位于主菜单。运行与验证见 [05 模块说明](../code/Assets/RealmOfInk/Shadow/README.md)。网页原型已实测，Unity 尚未运行。
