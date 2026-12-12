# 开发环境

安装 Unity Hub、Unity Editor 与 Web Build Support。C# 编辑可使用 Visual Studio 或 Rider；独立回归测试支持 .NET 8 SDK，Windows 另支持 Visual Studio Roslyn。

## 版本候选

工程采用 Unity **6000.0.65f1**、URP **17.0.4**、Test Framework **1.4.6** 作为版本候选，首次导入和团队确认后冻结。Packages/manifest.json 记录直接依赖，Unity 导入后提交生成的 packages-lock.json。

- [Unity 6000.0.65f1](https://unity.com/releases/editor/whats-new/6000.0.65f1)
- [URP 官方包依赖](https://github.com/Unity-Technologies/Graphics/blob/6000.0/staging/Packages/com.unity.render-pipelines.universal/package.json)
- [URP 17.0 API](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.0/api/UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.html)
- [CPU 相机坐标约定](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera-worldToCameraMatrix.html)

Unity Hub 中安装候选编辑器和 Web Build Support，使用本人合法 Unity 许可，打开 code 目录。待包导入与脚本编译结束，执行 Realm of Ink → Create Missing Project Assets。编辑器生成 URP 配置、MainGame、SpaceLab 和 Build Settings 后提交实际序列化资源。

仓库中的 .meta 为稳定 GUID 的初始元数据；后续 Unity 导入产生的实际元数据与包锁随同工程提交。
