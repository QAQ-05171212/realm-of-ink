using System;
using System.IO;
using RealmOfInk.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Lighting.Editor
{
    // Generates the module-03 standalone scene: a sphere (smooth specular), a cube
    // (faceted, to show Gouraud vs Phong) and a ground plane, lit by one shared
    // self-authored Phong light. Mirrors ProjectBootstrap.CreateScene.
    public static class LightingLabBuilder
    {
        private const string ScenePath = "Assets/RealmOfInk/Scenes/LightingLab.unity";
        private const string ShaderPath = "Assets/RealmOfInk/Lighting/Shaders/Phong.shader";

        [MenuItem("Realm of Ink/Create LightingLab")]
        public static void Create()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
                throw new InvalidOperationException("Import the Phong shader before generating LightingLab.");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightHost = new GameObject("PhongLight");
            PhongLightController controller = lightHost.AddComponent<PhongLightController>();
            controller.lightDirection = new Vector3(0.5f, 0.9f, 0.3f);

            Primitive(PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(3, 1, 3),
                Material(shader, "PhongGround", new Color(0.50f, 0.50f, 0.52f), 24f));
            Primitive(PrimitiveType.Sphere, "PhongSphere", new Vector3(-1.1f, 1.1f, 0f), Vector3.one,
                Material(shader, "PhongSphere", new Color(0.62f, 0.34f, 0.28f), 96f));
            Primitive(PrimitiveType.Cube, "PhongCube", new Vector3(1.1f, 1.1f, 0f), new Vector3(1.5f, 1.5f, 1.5f),
                Material(shader, "PhongCube", new Color(0.28f, 0.42f, 0.62f), 32f));

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.08f, 0.10f);
            camera.transform.position = new Vector3(0f, 2.2f, -5f);
            camera.transform.LookAt(new Vector3(0f, 1f, 0f));
            cameraObject.AddComponent<AudioListener>();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Scene save failed: " + ScenePath);
            Debug.Log("Realm of Ink: LightingLab generated at " + ScenePath);
        }

        private static Material Material(Shader shader, string name, Color baseColor, float shininess)
        {
            Material material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_SpecularColor", new Color(0.92f, 0.92f, 0.92f, 1f));
            material.SetFloat("_Shininess", shininess);
            return material;
        }

        private static GameObject Primitive(PrimitiveType kind, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(kind);
            item.name = name;
            item.transform.position = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            return item;
        }
    }
}
