#if UNITY_EDITOR
using RealmOfInk.Shared;
using UnityEditor;
using UnityEngine;

namespace RealmOfInk.Geometry
{
    public sealed partial class GeometryExperiments
    {
        private static readonly Color Ink = new Color32(17, 32, 38, 255);
        private static readonly Color Panel = new Color32(31, 52, 59, 255);
        private static readonly Color Jade = new Color32(89, 223, 197, 255);
        private static readonly Color Paper = new Color32(239, 244, 233, 255);
        private static readonly Color Muted = new Color32(168, 194, 196, 255);
        private static readonly Color Gold = new Color32(246, 193, 111, 255);
        private static readonly string[] Tabs = { "4.1   贝塞尔曲线", "4.2   桥梁细分", "4.3   网格验证" };
        private static readonly string[] Levels = { "4 段", "8 段", "16 段", "32 段", "64 段", "128 段" };
        private static readonly string[] Paths = { "直拱桥", "S 形弯桥" };
        private static readonly string[] Views = { "实体", "线框", "顶点", "法线", "棋盘格", "UV 展开" };
        private static readonly string[] Hints = {
            "拖动下方滑块旋转桥梁，俯仰角为负时可查看桥底。",
            "青色线条显示全部三角形边，包括背面的边。",
            "黄色标记表示顶点，硬边处的多个顶点可能重合。",
            "橙线表示法线方向，建议选择 8 段查看。",
            "每格宽 0.25 UV 单位。俯仰调到 90°，比较弯道内外格宽。",
            "各面独立缩放显示。下方检测结果统计整座桥。"
        };

        private Vector2 scroll;
        private Font uiFont;
        private GUIStyle label;
        private double copiedUntil;
        private float width, height;

        private void Text(Rect rect, string value, Color color, int size = 13, bool left = false)
        {
            label.fontSize = size;
            label.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            label.normal.textColor = color;
            GUI.Label(rect, value, label);
        }

        private bool Button(Rect rect, string value, bool active = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            EditorGUI.DrawRect(rect, active ? Jade : hover ? Color.Lerp(Panel, Jade, .2f) : Panel);
            Text(rect, value, active ? Ink : Paper);
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private int Choices(float y, string[] options, int current)
        {
            float step = (width - 28) / options.Length;
            for (int i = 0; i < options.Length; i++)
                if (Button(new Rect(16+i*step, y, step-4, 29), options[i], i == current))
                    return i;
            return current;
        }

        private void OnGUI()
        {
            if (audits.Count != 12 || curves.Count != 6 || bridges.Count != 6) return;
            if (label == null)
            {
                uiFont = ChineseHudFont.Create(14);
                label = new GUIStyle { font = uiFont ? uiFont : EditorStyles.label.font,
                    clipping = TextClipping.Clip };
            }
            if (Event.current.type == EventType.MouseMove) Repaint();
            wantsMouseMove = true;
            width = Mathf.Max(536, position.width - (position.height < 620 ? 18 : 0));
            height = Mathf.Max(600, position.height - (position.width < 554 ? 18 : 0));
            scroll = GUI.BeginScrollView(new Rect(0,0,position.width,position.height), scroll,
                new Rect(0,0,width,height));
            EditorGUI.DrawRect(new Rect(0,0,width,height), Ink);
            Text(new Rect(16,6,240,34), "山河入墨   /   几何实验室", Paper, 18, true);
            Text(new Rect(width-160,8,144,30), "02    图元与建模", Gold);
            int next = Choices(46, Tabs, mode);
            if (mode != next) copiedUntil = 0;
            mode = next;
            selected = Choices(83, Levels, selected);
            if (mode == 2) AuditPanel();
            else SamplingPanel();

            bool copied = EditorApplication.timeSinceStartup < copiedUntil;
            if (Button(new Rect(16,height-44,width-32,30), copied ? "已复制 12 组数据到剪贴板" :
                mode == 2 ? "复制网格检测数据  ·  CSV" : "复制曲线与桥梁实验数据  ·  CSV"))
            {
                EditorGUIUtility.systemCopyBuffer = mode == 2 ? AuditCsv() : Report();
                copiedUntil = EditorApplication.timeSinceStartup + 2;
            }
            GUI.EndScrollView();
        }

        private void OnInspectorUpdate()
        {
            if (copiedUntil <= 0) return;
            if (EditorApplication.timeSinceStartup >= copiedUntil) copiedUntil = 0;
            Repaint();
        }

        private void SamplingPanel()
        {
            var rows = mode == 0 ? curves : bridges;
            var sample = rows[selected];
            Text(new Rect(16,117,width-32,28), mode == 0 ?
                "三次贝塞尔曲线    /    固定四个控制点，按参数等距采样" :
                "桥面中心线    /    长 10    宽 2.6    拱高 1.8    厚 0.5", Muted);
            Rect area = new Rect(16,149,width-32,height-449);
            EditorGUI.DrawRect(area, Panel);
            if (Event.current.type == EventType.Repaint)
            {
                Handles.BeginGUI();
                Color old = Handles.color;
                float scale = Mathf.Min(area.width / 11, (area.height-22) / 3.1f);
                Vector3 Project(Vector3 p) => new Vector3(area.center.x+p.x*scale, area.yMax-12-p.y*scale);
                void Plot(Sample row, Color color, float thickness)
                {
                    Handles.color = color;
                    Handles.DrawAAPolyLine(thickness, System.Array.ConvertAll(row.points, Project));
                }
                Plot(rows[5], Muted, 5);
                Plot(sample, Jade, 2);
                Handles.color = old;
                Handles.EndGUI();
                if (selected <= 3)
                    foreach (var point in sample.points)
                    {
                        var p = Project(point);
                        EditorGUI.DrawRect(new Rect(p.x-2,p.y-2,4,4), Gold);
                    }
            }
            float y = area.yMax;
            Text(new Rect(16,y,116,30), "青色  当前折线", Jade);
            Text(new Rect(132,y,140,30), "灰色  128 段参考", Muted);
            Text(new Rect(272,y,width-288,30), $"最大偏差   {sample.maxError:F8}", Gold, 14);
            Text(new Rect(16,y+30,width-32,23), "比较 4097 个同参数位置，偏差单位为 Unity 长度单位。", Muted, 12);
            string[] headers = mode == 0 ? new[] { "段数", "采样点", "最大偏差" } :
                new[] { "段数", "中心点", "顶点", "三角形", "最大偏差" };
            float cell = (width-32)/headers.Length;
            for (int i = -1; i < rows.Count; i++)
            {
                Rect line = new Rect(16,y+56+(i+1)*27,width-32,26);
                if (i == selected || i % 2 == 0) EditorGUI.DrawRect(line, i == selected ? Panel : Color.Lerp(Ink,Panel,.4f));
                if (i == selected) EditorGUI.DrawRect(new Rect(16,line.y,3,26), Jade);
                var r = i < 0 ? null : rows[i];
                for (int j = 0; j < headers.Length; j++)
                {
                    string value = i < 0 ? headers[j] : j == 0 ? r.Segments.ToString() :
                        j == 1 ? r.points.Length.ToString() : j == headers.Length-1 ? r.maxError.ToString("F8") :
                        j == 2 ? r.vertices.ToString() : r.triangles.ToString();
                    Text(new Rect(16+j*cell,line.y,cell,26), value, i < 0 ? Muted : i == selected ? Jade : Paper);
                }
                if (i >= 0 && GUI.Button(line, GUIContent.none, GUIStyle.none)) selected = i;
            }
        }

        private void AuditPanel()
        {
            shape = Choices(120, Paths, shape);
            view = Choices(157, Views, view);
            var r = audits[shape*6+selected];
            Rect area = new Rect(16,194,width-32,height-443);
            EditorGUI.DrawRect(area, new Color32(22,32,40,255));
            DrawPreview(area,r);
            float y = area.yMax;
            Text(new Rect(16,y,width-32,30), Hints[view], Muted);
            if (view == 5) face = Choices(y+35,Faces,face);
            else
            {
                float span = (width-128)/2;
                float Angle(float x, string name, float angle, float limit)
                {
                    Text(new Rect(x,y+34,84,28), $"{name} {angle:F0}°", Paper);
                    return GUI.HorizontalSlider(new Rect(x+85,y+42,span-95,18), angle,-limit,limit);
                }
                yaw = Angle(16,"水平",yaw,180);
                pitch = Angle(16+span,"俯仰",pitch,90);
                if (Button(new Rect(width-104,y+34,88,28),"复位视角")) { yaw = 20; pitch = 30; }
            }
            Text(new Rect(16,y+71,width-32,30),
                $"{(r.Passed ? "检测通过" : "发现异常")}     /     {r.v.Length} 个顶点     /     {r.indices.Length/3} 个三角形",
                r.Passed ? Jade : Gold,15);
            string[] names = { "索引越界", "退化面", "绕序冲突", "非单位法线", "朝向异常", "UV 异常" };
            int[] counts = { r.badIndex,r.flat,r.winding,r.badNormal,r.inward,r.flatUV };
            float step = (width-28)/3;
            for (int i = 0; i < counts.Length; i++)
            {
                Rect cell = new Rect(16+i%3*step,y+107+i/3*36,step-4,32);
                EditorGUI.DrawRect(cell,Panel);
                Text(cell,$"{names[i]}    {counts[i]}",counts[i] == 0 ? Paper : Gold);
            }
        }
    }
}
#endif
