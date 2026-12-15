using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Shared
{
    public static class ChineseHudFont
    {
        // Only pass installed faces to Unity. Missing first entries can leave IMGUI blank.
        public static Font Create(int size)
        {
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames(), StringComparer.OrdinalIgnoreCase);
            foreach (var name in new[] { "Arial Unicode MS", "PingFang SC", "Microsoft YaHei",
                                         "SimHei", "Noto Sans CJK SC", "Source Han Sans SC", "Heiti SC" })
            {
                if (!installed.Contains(name)) continue;
                var font = Font.CreateDynamicFontFromOSFont(name, size);
                if (font && font.HasCharacter('庭') && font.HasCharacter('墨')) return font;
                if (font) UnityEngine.Object.Destroy(font);
            }
            return null;
        }
    }
}
