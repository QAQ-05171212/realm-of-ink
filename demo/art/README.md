# 康园山海实测画面

## Unity Windows

[两笔闪电](unity-freehand.png) · [横线击中光塔](unity-impact.png) · [五兽同场](unity-pack.png) · [前往康乐园](unity-street.png)

前两张来自 Windows 程序的碰撞回归。镜头先对准金乌，再转向侧塔。高笔迹先接触陨星，低平横线穿过陨星下方，击中光塔。后两张记录飞行和沿灯列抵达河岸的主线演示。

[雨庭反射开启](unity-rain.png) · [反射关闭](unity-dry.png) · [空间实验室](unity-space.png) · [光影实验室](unity-shadow.png)

上述四张 1440 × 900 画面来自解压后的 Windows x64 程序。反射开关前后使用同一机位，金乌、雨滴和树冠附近的灯光处于实时动画中。观察下方石板的窗光和神树倒影。两张实验室画面来自同一个程序的不同场景。

[学院楼](unity-campus.png) · [第一人称施法](unity-first.png) · [红棉试炼](unity-guardian.png)

主线画面取自 Windows 玩家程序自动演示的 1280 × 800 相机输出。两组采集均不含界面。运行与操作说明见[Windows 版](../../release/README.md)。

## 浏览器

以下画面取自 Windows Chrome 158 的浏览器实际运行。场景、模型与角色由实时三维代码渲染。封面、造物馆与水墨画面采用 1600 × 1000 视口，战斗画面采用 1280 × 800。

![康园山海游戏封面](cover.png)

[怀士堂](huaishi.png) · [应龙](yinglong.png) · [红棉镇灵兽](guardian.png) · [水墨画境](ink-world.png) · [实际战斗](combat.png)

`browser-results.json` 记录七件模型查看、网格与环绕、GLB 下载和回读、根入口、图志、画质、留影及手机布局检查。下载的应龙 GLB 为 3,667,536 字节，回读后三角面与源模型一致，贴图嵌入文件。GLB 可从在线造物馆直接导出。

`journey-results.json` 是均衡档下的完整键鼠回归。测试通过真实移动、E 交互、R 世界切换、P 投影、场景目标点击和战斗输入完成十项检查，包括战败重试、两个 Boss 阶段、结算与重玩。`software-journey-results.json` 是流畅档 SwiftShader 回归。文件中的 wallSeconds 为自动化脚本墙钟时间。

原庭院、空间实验室及光影实验室另行通过操作回归。36 项 Node 测试和七件 OBJ 独立检查的复现命令见[美术说明](../../docs/art/VISUAL_UPGRADE.md)。
