using System;
using System.IO;
using System.Linq;
using RealmOfInk.Lighting;
using RealmOfInk.Shadow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Lighting.Editor
{
    // Joint validation scene for module 03 (Lighting) + module 05 (Shadow). The
    // same sphere / cube / ground trio from LightingLab is lit by our self-authored
    // Phong light, while module 05's CustomShadowMap renders an independent depth
    // map the Phong shader samples to darken occluded direct light. The two light
    // directions are kept identical (both derived from the same directional Light)
    // so the shadowed region matches where our light actually illuminates.
    public static class LightingShadowLabBuilder
    {
        public const string ScenePath = "Assets/RealmOfInk/Scenes/LightingShadowLab.unity";
        private const string ShaderPath = "Assets/RealmOfInk/Lighting/Shaders/Phong.shader";

        [MenuItem("Realm of Ink/03/Create LightingShadowLab")]
        public static void Create()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
                throw new InvalidOperationException("Import the Phong shader before generating LightingShadowLab.");

            Shader depthShader = Shader.Find("Hidden/RealmOfInk/ShadowDepth");
            if (depthShader == null)
                throw new InvalidOperationException("Import module 05's ShadowDepth shader before generating LightingShadowLab.");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Shared light direction: the directional Light owns the world-space
            // orientation; both our Phong uniforms and 05's shadow frustum follow it.
            var lightObject = new GameObject("Independent shadow light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.intensity = 1.2f;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var controller = lightObject.AddComponent<PhongLightController>();
            controller.lightDirection = -light.transform.forward;
            controller.lightColor = light.color;
            controller.lightIntensity = light.intensity;
            controller.ambientColor = new Color(0.16f, 0.16f, 0.18f, 1f);

            Renderer ground = Primitive(PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(3, 1, 3),
                Material(shader, "PhongGround", new Color(0.50f, 0.50f, 0.52f), 24f));
            Renderer sphere = Primitive(PrimitiveType.Sphere, "PhongSphere", new Vector3(-1.1f, 1.1f, 0f), Vector3.one,
                Material(shader, "PhongSphere", new Color(0.62f, 0.34f, 0.28f), 96f));
            Renderer cube = Primitive(PrimitiveType.Cube, "PhongCube", new Vector3(1.1f, 1.1f, 0f), new Vector3(1.5f, 1.5f, 1.5f),
                Material(shader, "PhongCube", new Color(0.28f, 0.42f, 0.62f), 32f));

            var provider = new GameObject("Custom shadow provider").AddComponent<CustomShadowMap>();
            var centre = new GameObject("Light frustum centre").transform;
            centre.position = new Vector3(0f, 0.8f, 0f);
            provider.Configure(light, centre, new[] { ground, sphere, cube }, depthShader);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.08f, 0.10f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 80f;
            camera.transform.position = new Vector3(0f, 3.6f, -6f);
            camera.transform.LookAt(new Vector3(0f, 0.9f, 0f));
            cameraObject.AddComponent<AudioListener>();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Scene save failed: " + ScenePath);
            Register();
            Debug.Log("Realm of Ink: LightingShadowLab generated at " + ScenePath);
        }

        private static void Register()
        {
            if (!EditorBuildSettings.scenes.Any(item => item.path == ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes
                    .Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
        }

        private static Material Material(Shader shader, string name, Color baseColor, float shininess)
        {
            Material material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_SpecularColor", new Color(0.92f, 0.92f, 0.92f, 1f));
            material.SetFloat("_Shininess", shininess);
            return material;
        }

        private static Renderer Primitive(PrimitiveType kind, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(kind);
            item.name = name;
            item.transform.position = position;
            item.transform.localScale = scale;
            Renderer renderer = item.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }
    }
}
