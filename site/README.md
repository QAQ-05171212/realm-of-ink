# 空间实验室网页体验

本入口展示 01 的空间计算和相机交互，可环绕标定台，切换透视与正交，比较屏幕投影并查看射线与工作平面的交点。浏览器使用 Three.js 做光栅化，`space.mjs` 给出计算过程，Unity 工程中的数学内核与测试位于 `code/`。

```bash
npm ci
npm test
npm run build
```

发布工作流在 Pages 项目子路径下启动 Chromium，依次检查两种投影、两次拾取、环绕、显示视锥和重置。
