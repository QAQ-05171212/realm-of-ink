# 程序化资源

本目录用于确定性、参数化的原创建模脚本。灰盒采用 Unity 图元；校园建筑、红棉树、山河笔和石兽按几何与玩法模块的协作安排逐项制作。每项资源附参数、版本、来源、尺度、法线、UV、三角面与实际预览记录。

山河笔样件由笔尖、笔杆和饰件的半径剖面生成，沿周向连接三角面，并独立处理 UV 接缝。下列命令导出米制 OBJ 和 MTL。

```bash
python tools/art/brush_study.py --segments 32 --length 0.741
```

默认写入 `artifacts/art`。预览及对应导出位于 [demo/models](../../demo/models)。
