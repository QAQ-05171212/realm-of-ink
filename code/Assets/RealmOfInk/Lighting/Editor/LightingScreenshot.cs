using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealmOfInk.Lighting.Editor
{
    // Renders the LightingLab scene offscreen and writes PNG evidence screenshots.
    // Run headless via: Unity -batchmode -projectPath <code> -executeMethod
    // RealmOfInk.Lighting.Editor.LightingScreenshot.Capture -quit
    public static class LightingScreenshot
    {
        private const string ScenePath = "Assets/RealmOfInk/Scenes/LightingLab.unity";

        public static void Capture()
        {
            if (!File.Exists(ScenePath))
                LightingLabBuilder.Create();

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.08f, 0.10f);
                cam.transform.position = new Vector3(0f, 2.2f, -5f);
                cam.transform.LookAt(new Vector3(0f, 1f, 0f));
                go.AddComponent<AudioListener>();
            }

            // Match PhongLightController defaults so the edit-mode render sees a
            // defined light (its Awake/Apply only run in play mode).
            Vector3 lightDir = new Vector3(0.5f, 0.9f, 0.3f).normalized;
            Shader.SetGlobalVector("_LightDir", new Vector4(lightDir.x, lightDir.y, lightDir.z, 0f));
            Shader.SetGlobalColor("_LightColor", Color.white * 1.2f);
            Shader.SetGlobalColor("_AmbientColor", new Color(0.16f, 0.16f, 0.18f, 1f));

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string outDir = Path.Combine(repoRoot, "demo", "lighting");
            Directory.CreateDirectory(outDir);

            // Phong shading (per-pixel).
            Shader.DisableKeyword("_GOURAUD");
            Render(cam, Path.Combine(outDir, "phong_perpixel.png"));

            // Gouraud shading (per-vertex).
            Shader.EnableKeyword("_GOURAUD");
            Render(cam, Path.Combine(outDir, "gouraud_pervertex.png"));

            Debug.Log("Lighting screenshots written to " + outDir);
        }

        private static void Render(Camera cam, string path)
        {
            const int w = 1920;
            const int h = 1080;
            float oldAspect = cam.aspect;
            cam.aspect = (float)w / h;

            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            cam.aspect = oldAspect;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
