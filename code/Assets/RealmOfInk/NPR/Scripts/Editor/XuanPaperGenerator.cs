using System.IO;
using UnityEditor;
using UnityEngine;

namespace RealmOfInk.NPR.Editor
{
    public static class XuanPaperGenerator
    {
        private const string OutputFolder = "Assets/RealmOfInk/NPR/Textures";
        private const string OutputPath = "Assets/RealmOfInk/NPR/Textures/XuanPaper_Seamless.asset";

        [MenuItem("Realm of Ink/NPR/Generate Seamless Xuan Paper Texture")]
        public static void Generate()
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "XuanPaper_Seamless";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;

                    float n1 = Mathf.PerlinNoise(u * 12f, v * 12f);
                    float n2 = Mathf.PerlinNoise(u * 48f + 19.3f, v * 48f + 7.1f);
                    float n3 = Mathf.PerlinNoise(u * 120f + 41.7f, v * 120f + 83.2f);

                    float fiber = Mathf.Abs(n2 - 0.5f) * 2f;
                    float grain = Mathf.Lerp(n1, 1f - fiber, 0.45f) * 0.75f + n3 * 0.25f;
                    byte val = (byte)Mathf.Clamp(Mathf.RoundToInt(grain * 255f), 0, 255);

                    pixels[y * size + x] = new Color32(val, val, val, 255);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, false);

            if (!Directory.Exists(OutputFolder))
                Directory.CreateDirectory(OutputFolder);

            AssetDatabase.CreateAsset(tex, OutputPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Generated Xuan Paper texture asset at {OutputPath}");
        }
    }
}