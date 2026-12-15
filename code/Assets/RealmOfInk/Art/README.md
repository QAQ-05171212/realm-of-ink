# 康园山海美术资源

`Kangleyuan/` 保存七件米制 OBJ、MTL、15 张原创程序化 PNG 和模型统计。生成源为仓库 `site/art/`，复现与文化依据见 [美术说明](../../../../docs/art/VISUAL_UPGRADE.md)。

Unity 6000.0.65f1 打开工程后，先执行 `Realm of Ink > Art > Prepare Kangleyuan Materials`，再执行 `Create Kangleyuan Art Scene`。工具通过 Unity Editor API 创建展示场景、配置 URP 材质、法线贴图和叶片裁切，并保留已有场景。运行展示场景时右键环绕、滚轮缩放。

`Add Backdrop to Current MainGame` 可向当前打开的 MainGame 添加独立背景根节点，Undo 可撤销，原有角色、绘桥、机关和战斗逻辑保持各自接口。导入后的实际渲染、04 水墨透明叶片与完整关卡按指定 Unity 版本验收。

初始 OBJ、PNG 和 MTL 元数据保留稳定 GUID；Unity 首次导入后提交实际生成的 Importer 元数据。角色 OBJ 为静态姿态模型，网页造物馆导出的 GLB 保留节点层级与贴图。网页版的程序动作由 `site/art/creatures.mjs` 驱动，Unity 角色行为继续使用 06 模块。
