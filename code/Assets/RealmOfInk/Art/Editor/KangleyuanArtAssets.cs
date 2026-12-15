using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Art.Editor
{
    public static class KangleyuanArtAssets
    {
        private const string Folder = "Assets/RealmOfInk/Art/Kangleyuan";
        private const string Showcase = "Assets/RealmOfInk/Scenes/KangleyuanArt.unity";
        private static readonly string[] Models = { "HuaishiHall", "Yinglong", "Wenyao", "Banyan", "Pavilion", "Scholar", "Guardian" };

        [MenuItem("Realm of Ink/Art/Prepare Kangleyuan Materials")]
        public static void PrepareMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("The project URP Lit shader is required.");
            string materialFolder = Folder + "/Materials";
            if (!AssetDatabase.IsValidFolder(materialFolder)) AssetDatabase.CreateFolder(Folder, "Materials");
            foreach (string path in Directory.GetFiles(Folder + "/Textures", "*.png"))
            {
                string assetPath = path.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (!importer) throw new InvalidOperationException("Texture import is incomplete: " + assetPath);
                importer.textureType = path.Contains("_normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !path.Contains("_normal");
                importer.alphaIsTransparency = path.Contains("canopy");
                importer.wrapMode = path.Contains("canopy") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }
            foreach (string name in Models)
            {
                string modelPath = Folder + "/" + name + ".obj";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
                if (!model || !importer) throw new InvalidOperationException("Model import is incomplete: " + modelPath);
                importer.globalScale = 1f;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                    foreach (Material original in renderer.sharedMaterials)
                    {
                        if (!original) continue;
                        string key = original.name;
                        string path = materialFolder + "/" + key + ".mat";
                        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (!material)
                        {
                            material = new Material(shader) { name = key };
                            AssetDatabase.CreateAsset(material, path);
                        }
                        ConfigureMaterial(material, original, key);
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), key), material);
                    }
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Kangleyuan art materials prepared. Open the art scene for visual validation.");
        }

        private static void ConfigureMaterial(Material material, Material source, string key)
        {
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            Color baseColor = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.color : Color.white;
            material.SetColor("_BaseColor", baseColor);
            string textureName = key == "wing_membrane" ? "scale" : key;
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/" + textureName + "_color.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/" + textureName + "_normal.png");
            if (color) { material.SetTexture("_BaseMap", color); material.SetColor("_BaseColor", key == "stone" ? new Color(.74f, .74f, .74f) : Color.white); }
            if (normal) { material.SetTexture("_BumpMap", normal); material.SetFloat("_BumpScale", .65f); material.EnableKeyword("_NORMALMAP"); }
            material.SetFloat("_Metallic", key == "gold" ? .76f : key == "jade" || key == "scale" ? .18f : 0f);
            material.SetFloat("_Smoothness", key == "gold" ? .64f : key == "jade" || key == "scale" ? .62f : .2f);
            if (key == "canopy")
            {
                material.SetFloat("_AlphaClip", 1f); material.SetFloat("_Cutoff", .38f);
                material.EnableKeyword("_ALPHATEST_ON"); material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (key == "canopy" || key == "wing_membrane" || key == "ivory") material.SetFloat("_Cull", (float)CullMode.Off);
            if (key == "glow" || key == "eye")
            {
                material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", key == "eye" ? new Color(.35f, 1.5f, 1.1f) : new Color(2.4f, 1.6f, .6f));
            }
            EditorUtility.SetDirty(material);
        }

        [MenuItem("Realm of Ink/Art/Create Kangleyuan Art Scene")]
        public static void CreateShowcase()
        {
            PrepareMaterials();
            if (File.Exists(Showcase)) { Debug.Log("KangleyuanArt already exists; edited scene preserved."); return; }
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root = new GameObject("Kangleyuan Art");
                var motion = root.AddComponent<KangleyuanArtMotion>();
                Model("HuaishiHall", root.transform, new Vector3(0f, 0f, 10f), .85f);
                motion.dragon = Model("Yinglong", root.transform, new Vector3(1f, 12f, 14f), 1f).transform;
                Model("Pavilion", root.transform, new Vector3(12f, 0f, -2f), .8f);
                Model("Scholar", root.transform, new Vector3(0f, 0f, -9f), 1f);
                Model("Guardian", root.transform, new Vector3(8f, 0f, 0f), 1f);
                for (int i = 0; i < 6; i++) Model("Banyan", root.transform, new Vector3(i % 2 == 0 ? -13f : 16f, 0f, -9f + i * 5f), .9f);
                motion.fish = new Transform[5];
                for (int i = 0; i < motion.fish.Length; i++) motion.fish[i] = Model("Wenyao", root.transform, new Vector3(i * 2f, 6f, 5f), .55f).transform;
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Garden ground"; ground.transform.SetParent(root.transform, false); ground.transform.localScale = new Vector3(7f, 1f, 8f);
                ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/stone.mat");
                var light = new GameObject("Garden sun").AddComponent<Light>();
                light.type = LightType.Directional; light.color = new Color(1f, .85f, .65f); light.intensity = 2.5f;
                light.shadows = LightShadows.Soft; light.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
                var camera = new GameObject("Art Camera").AddComponent<Camera>();
                camera.tag = "MainCamera"; camera.fieldOfView = 52f; camera.farClipPlane = 300f;
                camera.transform.position = new Vector3(22f, 16f, -30f); camera.transform.LookAt(new Vector3(0f, 6f, 8f));
                var target = new GameObject("Art view target").transform; target.position = new Vector3(0f, 5f, 8f);
                motion.exhibitCamera = camera; motion.exhibitTarget = target;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.5f, .65f, .65f); RenderSettings.ambientEquatorColor = new Color(.35f, .43f, .4f); RenderSettings.ambientGroundColor = new Color(.17f, .2f, .17f);
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(.49f, .58f, .53f); RenderSettings.fogDensity = .006f;
                if (!EditorSceneManager.SaveScene(scene, Showcase)) throw new IOException("Art scene save failed.");
                Debug.Log("KangleyuanArt scene created. Right mouse orbits; wheel adjusts distance.");
            }
            finally
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [MenuItem("Realm of Ink/Art/Add Backdrop to Current MainGame")]
        public static void AddBackdrop()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/RealmOfInk/Scenes/MainGame.unity") throw new InvalidOperationException("Open MainGame before adding this backdrop.");
            foreach (GameObject existing in scene.GetRootGameObjects()) if (existing.name == "Kangleyuan Backdrop") return;
            PrepareMaterials();
            var root = new GameObject("Kangleyuan Backdrop"); Undo.RegisterCreatedObjectUndo(root, "Add Kangleyuan backdrop");
            var motion = root.AddComponent<KangleyuanArtMotion>();
            Model("HuaishiHall", root.transform, new Vector3(0f, 0f, 22f), .65f);
            Model("Pavilion", root.transform, new Vector3(10.5f, 0f, -1f), .65f);
            motion.dragon = Model("Yinglong", root.transform, new Vector3(1f, 11f, 8f), .85f).transform;
            for (int i = 0; i < 4; i++) Model("Banyan", root.transform, new Vector3(i % 2 == 0 ? -11f : 12f, 0f, -8f + i * 5f), .75f);
            motion.fish = new Transform[4];
            for (int i = 0; i < 4; i++) motion.fish[i] = Model("Wenyao", root.transform, new Vector3(i * 2f, 6f, 1f), .45f).transform;
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
        }

        private static GameObject Model(string name, Transform parent, Vector3 position, float scale)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".obj");
            if (!source) throw new FileNotFoundException("Missing model " + name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            instance.name = name; instance.transform.localPosition = position; instance.transform.localScale = Vector3.one * scale;
            return instance;
        }
    }
}
