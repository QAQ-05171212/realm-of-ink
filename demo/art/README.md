# 康园山海实测画面

本目录 PNG 直接取自 Windows Chrome 158 的浏览器实际运行。场景、模型与角色由实时三维代码渲染。封面、造物馆与水墨画面采用 1600 × 1000 视口，战斗画面采用 1280 × 800。

![康园山海游戏封面](cover.png)

[怀士堂](huaishi.png) · [应龙](yinglong.png) · [红棉镇灵兽](guardian.png) · [水墨画境](ink-world.png) · [实际战斗](combat.png)

`browser-results.json` 记录七件模型查看、网格与环绕、GLB 下载和回读、根入口、图志、画质、留影及手机布局检查。下载的应龙 GLB 为 3,667,536 字节，回读后三角面与源模型一致，贴图嵌入文件。GLB 可从在线造物馆直接导出。

`journey-results.json` 是均衡档下的完整键鼠回归。测试通过真实移动、E 交互、R 世界切换、P 投影、场景目标点击和战斗输入完成十项检查，包括战败重试、两个 Boss 阶段、结算与重玩。`software-journey-results.json` 是流畅档 SwiftShader 回归。文件中的 wallSeconds 为自动化脚本墙钟时间。

原庭院、空间实验室及光影实验室另行通过操作回归。36 项 Node 测试和七件 OBJ 独立检查的复现命令见[美术说明](../../docs/art/VISUAL_UPGRADE.md)。Unity 对应资源与工具已入库，Editor 导入、材质画面及构建在指定 Unity 版本中验收。
