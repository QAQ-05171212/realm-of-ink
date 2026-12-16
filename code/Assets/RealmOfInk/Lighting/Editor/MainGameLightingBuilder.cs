using System;
using System.Collections.Generic;
using System.IO;
using RealmOfInk.Lighting;
using RealmOfInk.Shadow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Lighting.Editor
{
    // Applies module 03's self-authored Phong lighting to the shared MainGame
    // graybox so the joint scene shows 03's light in place alongside the other
    // modules (first-round main scene integration). Regenerable via the menu,
    // mirroring ProjectBootstrap / LightingLabBuilder. Graybox renderers (URP Lit)
    // are switched to the RealmOfInk/Phong shader and driven by a single
    // PhongLightController on the scene's directional light. When module 05's
    // ShadowDepth shader is present we also attach a CustomShadowMap so the joint
    // scene demonstrates 03's light + 05's shadow together.
    public static class MainGameLightingBuilder
    {
        public const string ScenePath = "Assets/RealmOfInk/Scenes/MainGame.unity";
        private const string PhongShaderPath = "Assets/RealmOfInk/Lighting/Shaders/Phong.shader";
        private const string UrpLitShader = "Universal Render Pipeline/Lit";

        [MenuItem("Realm of Ink/03/Apply Lighting to MainGame")]
        public static void Apply()
        {
            if (!File.Exists(ScenePath))
                throw new InvalidOperationException(
                    "MainGame is missing; run 'Realm of Ink/Create Missing Project Assets' first.");

            Shader phong = AssetDatabase.LoadAssetAtPath<Shader>(PhongShaderPath);
            if (phong == null)
                throw new InvalidOperationException("Import the Phong shader before lighting MainGame.");

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Light light = FindDirectionalLight(scene);
            if (light == null)
                throw new InvalidOperationException("MainGame has no directional light to drive Phong.");

            Renderer[] graybox = FindGrayboxRenderers(scene);
            if (graybox.Length == 0)
                throw new InvalidOperationException("MainGame has no graybox (URP Lit) renderers to relight.");

            // 03: one shared Phong light drives every Phong material through global
            // uniforms; per-object colour stays on the material.
            PhongLightController controller = light.GetComponent<PhongLightController>();
            if (controller == null)
                controller = light.gameObject.AddComponent<PhongLightController>();
            controller.lightDirection = -light.transform.forward;
            controller.lightColor = light.color;
            controller.lightIntensity = light.intensity;
            controller.ambientColor = new Color(0.16f, 0.16f, 0.18f, 1f);
            controller.shadingMode = PhongLightController.ShadingMode.Phong;

            Relight(graybox, phong);

            // 05: joint shadow, only when the shadow module is present.
            Shader depthShader = Shader.Find("Hidden/RealmOfInk/ShadowDepth");
            if (depthShader != null)
                AttachShadow(light, graybox, depthShader);

            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Scene save failed: " + ScenePath);
            Debug.Log("Realm of Ink: applied 03 Phong lighting (+05 shadow) to MainGame, " +
                graybox.Length + " renderers relit.");
        }

        private static Light FindDirectionalLight(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Light found = root.GetComponentInChildren<Light>();
                if (found != null && found.type == LightType.Directional)
                    return found;
            }
            return null;
        }

        private static Renderer[] FindGrayboxRenderers(Scene scene)
        {
            var result = new List<Renderer>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    Material material = renderer.sharedMaterial;
                    if (material != null && material.shader != null && material.shader.name == UrpLitShader)
                        result.Add(renderer);
                }
            }
            return result.ToArray();
        }

        private static void Relight(Renderer[] renderers, Shader phong)
        {
            var byColor = new Dictionary<Color, Material>();
            foreach (Renderer renderer in renderers)
            {
                Color baseColor = renderer.sharedMaterial.HasProperty("_BaseColor")
                    ? renderer.sharedMaterial.GetColor("_BaseColor") : Color.gray;
                if (!byColor.TryGetValue(baseColor, out Material material))
                {
                    material = new Material(phong) { name = "PhongGraybox" };
                    material.SetColor("_BaseColor", baseColor);
                    material.SetColor("_SpecularColor", new Color(0.92f, 0.92f, 0.92f, 1f));
                    material.SetFloat("_Shininess", 48f);
                    byColor[baseColor] = material;
                }
                renderer.sharedMaterial = material;
            }
        }

        private static void AttachShadow(Light light, Renderer[] casters, Shader depthShader)
        {
            CustomShadowMap provider = UnityEngine.Object.FindFirstObjectByType<CustomShadowMap>();
            if (provider != null) return; // already integrated

            var holder = new GameObject("Custom shadow provider");
            provider = holder.AddComponent<CustomShadowMap>();

            var centre = new GameObject("Light frustum centre").transform;
            centre.position = new Vector3(0f, 0.8f, 0f);
            provider.Configure(light, centre, casters, depthShader);
        }
    }
}
