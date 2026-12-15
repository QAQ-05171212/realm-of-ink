using System.IO;
using System.Reflection;
using RealmOfInk.Shadow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealmOfInk.Lighting.Editor
{
    // Renders the joint LightingShadowLab scene offscreen and writes shadow on/off
    // evidence. Module 05's CustomShadowMap subscribes to
    // RenderPipelineManager.beginCameraRendering from its OnEnable, but Unity does
    // not run MonoBehaviour OnEnable/OnDisable lifecycle callbacks in batch edit
    // mode when a scene is loaded. We therefore drive those two callbacks by
    // reflection so the provider subscribes/unsubscribes exactly as it would in
    // play mode, without touching module 05's source. Run headless via:
    //   Unity -batchmode -projectPath <code> -executeMethod
    //   RealmOfInk.Lighting.Editor.LightingShadowScreenshot.Capture -quit
    public static class LightingShadowScreenshot
    {
        public static void Capture()
        {
            const string scenePath = LightingShadowLabBuilder.ScenePath;
            if (!File.Exists(scenePath))
                LightingShadowLabBuilder.Create();

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Drive the Phong uniforms from the scene's own controller so the
            // screenshot matches runtime exactly (controller Awake/Apply run only
            // in play mode, so we re-apply its serialised values here).
            PhongLightController controller = Object.FindFirstObjectByType<PhongLightController>();
            if (controller == null)
            {
                Debug.LogError("LightingShadowLab has no PhongLightController.");
                return;
            }
            Vector3 dir = controller.lightDirection.sqrMagnitude > 1e-6f
                ? controller.lightDirection.normalized : Vector3.up;
            Shader.SetGlobalVector("_LightDir", new Vector4(dir.x, dir.y, dir.z, 0f));
            Shader.SetGlobalColor("_LightColor", controller.lightColor * controller.lightIntensity);
            Shader.SetGlobalColor("_AmbientColor", controller.ambientColor);

            Camera cam = Camera.main;
            CustomShadowMap provider = Object.FindFirstObjectByType<CustomShadowMap>();
            if (cam == null || provider == null)
            {
                Debug.LogError("LightingShadowLab is missing a camera or shadow provider.");
                return;
            }

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string outDir = Path.Combine(repoRoot, "demo", "lighting");
            Directory.CreateDirectory(outDir);

            // Shadow ON, per-pixel Phong shading.
            Shader.DisableKeyword("_GOURAUD");
            InvokeLifecycle(provider, "OnEnable");
            Render(cam, Path.Combine(outDir, "shadow_phong.png"));
            Debug.Log("shadow_phong: drew " + provider.DrawCount +
                " casters, frame valid=" + provider.TryGetFrame(out _));

            // Shadow OFF: OnDisable unsubscribes and clears _ROI_ShadowValid, so
            // the Phong shader's ROI_ShadowVisibility returns 1 (fully lit).
            InvokeLifecycle(provider, "OnDisable");
            Render(cam, Path.Combine(outDir, "shadow_off.png"));

            // Shadow ON, per-vertex Gouraud shading (coarse per-vertex sampling).
            InvokeLifecycle(provider, "OnEnable");
            Shader.EnableKeyword("_GOURAUD");
            Render(cam, Path.Combine(outDir, "shadow_gouraud.png"));

            Debug.Log("Lighting shadow screenshots written to " + outDir);
        }

        private static void InvokeLifecycle(CustomShadowMap provider, string method)
        {
            MethodInfo info = typeof(CustomShadowMap).GetMethod(
                method, BindingFlags.Instance | BindingFlags.NonPublic);
            if (info == null)
            {
                Debug.LogError("CustomShadowMap has no " + method + " method.");
                return;
            }
            info.Invoke(provider, null);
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
