# WebGL 与 GitHub Pages

项目根入口打开 [康园山海](https://yytbit.github.io/realm-of-ink/)。另有[三维造物馆](https://yytbit.github.io/realm-of-ink/atelier.html)、[原庭院原型](https://yytbit.github.io/realm-of-ink/courtyard.html)、[空间实验室](https://yytbit.github.io/realm-of-ink/space-lab.html)与[光影实验室](https://yytbit.github.io/realm-of-ink/shadow-lab.html)。当前发布 `site/` 的实时浏览器游戏与模型查看器。Unity 项目使用 `code/` 构建 Windows 和 WebGL。

`Realm of Ink browser builds` 在主分支的网页源码更新后执行 Node 单元测试、静态构建、康园归卷及庭院通关回归与实验室操作检查，再发布到 Pages。康园归卷通过实际键鼠输入检查探索、读档、双世界机关、两种投影拾取、失败重试、两阶段战斗、结算和重新启程。光影实验室另行检查实际深度读回、接收阴影、光源与遮挡物移动、Bias、PCF 和深度编码端点。三维场景由浏览器实时渲染，运行截图及光影读回结果保存在 Actions 构建记录中。

美术流水线另行重复生成七件 OBJ，并与交付文件逐字节比较。造物馆检查所有模型、网格模式、GLB 下载和实际回读；游戏检查图志来源、解锁、三档画质、手机布局及真实画面留影。软件渲染通关回归使用流畅档和 960 × 600 视口；均衡、精致效果由美术检查覆盖。所有检查通过后才发布当前提交。

## 本地验证

设置 UNITY_EDITOR 为候选版本的 Unity.exe 完整路径，依次运行。

```powershell
./tools/test-space.ps1
./tools/unity.ps1 -Task Prepare
./tools/unity.ps1 -Task EditMode
./tools/unity.ps1 -Task PlayMode
./tools/unity.ps1 -Task Windows
./tools/unity.ps1 -Task WebGL
python tools/verify_webgl.py artifacts/WebGL
python -m http.server 8000 --directory artifacts/WebGL
```

浏览器打开 `http://localhost:8000`，验证加载、场景切换、交互、分辨率和控制台。记录具体构建提交、浏览器及实际结果。WebGL 使用未压缩数据，适配 Pages 的静态文件服务；后续压缩策略通过实际测试调整。

## 自动构建

`Project checks` 在 push 和 PR 上执行目录、依赖、元数据及独立 C# 回归。

`Unity WebGL and Pages` 在 GitHub 托管的 Linux runner 使用 GameCI。配置 `unity-build` 环境并将允许部署的分支限定为 main。根据 Unity 许可类型在该环境设置 GameCI 所需 Secrets，具体见 [GameCI 许可配置](https://game.ci/docs/github/activation/)。

仓库变量 `UNITY_BUILD_ENABLED=true` 开启 WebGL 构建。流水线生成工程资源、构建并检查 WebGL，运行 EditMode 和 PlayMode，再以项目子路径启动 Chromium，检查主场景加载并保存截图。课程用 Windows 构建使用上面的本地命令。

GitHub Pages 使用 GitHub Actions。首次 Unity WebGL 浏览器验证完成后，设置 `WEBGL_DEPLOY_ENABLED=true` 可切换到 Unity 构建。后续主分支的构建、自动测试与 Chromium 启动验证通过后，由 Pages 发布 Unity WebGL 产物。

Pages 部署作用于当前项目仓库。个人主页的源码、主题和域名配置保留原有设置。

参考 [GitHub Pages 自定义工作流](https://docs.github.com/en/pages/getting-started-with-github-pages/using-custom-workflows-with-github-pages)。
