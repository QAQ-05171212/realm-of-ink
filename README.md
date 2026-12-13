# 山河入墨 · Realm of Ink

中山大学康乐园的数字漫游

《山河入墨》以中山大学康乐园为场景原型，从岭南建筑和校园文脉出发，在 AI 时代以三维交互呈现中华优秀传统文化。项目以文化传承和文化自信为设计立意，玩家在校园庭院与水墨画境之间探索，借助绘画生成的物体解开机关、跨越断路并完成试炼。

项目以实时计算机图形学为技术主线，将空间变换、参数曲线、网格生成、光照着色、阴影与动画组织为可独立验证的模块。

[试玩主场景 · 墨起康园](https://yytbit.github.io/realm-of-ink/) · [空间实验室](https://yytbit.github.io/realm-of-ink/space-lab.html)

浏览器主场景提供 01 的第三人称相机、空间机关、双世界通路与关卡结算。操作为 WASD 移动、拖动镜头、点击机关或按 E 激活、R 切换世界。

## 技术架构

Unity URP · C# · HLSL · 程序化建模

| 模块 | 内容 |
|---|---|
| 空间交互 | 相机、投影与反投影、射线拾取、世界状态 |
| 几何生成 | 基础图元、Bezier 曲线、笔画生成与网格查看 |
| 光照着色 | Phong 光照、Gouraud 与 Phong shading |
| 水墨渲染 | 纹理映射、轮廓、墨色与视觉过渡 |
| 实时阴影 | Shadow Mapping、深度比较与光照联合验证 |
| 动画战斗 | 角色、插值、碰撞、实体行为与关卡战斗 |

## 开发

使用 Unity Hub 打开 `code/` 目录。版本、初始化和测试步骤见 [开发环境](docs/ENVIRONMENT.md)。

- [工程架构](docs/ARCHITECTURE.md)与[共享接口](docs/CONTRACTS.md)
- [模块分工与协作](docs/TEAM.md)
- [功能进度](docs/STATUS.md)、[验收](docs/ACCEPTANCE.md)与[空间数学测试](docs/VERIFICATION.md)
- [资源来源](docs/ASSET_LICENSES.md)

主分支为 `main`，各模块在独立分支开发，通过 PR 集成。接口与版本变更共同确认。

网页试玩采用 GitHub Pages 项目部署。构建方式见 [部署说明](docs/DEPLOYMENT.md)。
