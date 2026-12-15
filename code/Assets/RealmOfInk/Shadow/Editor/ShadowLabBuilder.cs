using System.IO;
using System.Linq;
using RealmOfInk.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Shadow.Editor
{
    public static class ShadowLabBuilder
    {
        public const string ScenePath = "Assets/RealmOfInk/Scenes/ShadowLab.unity";
        public const string JointScenePath = "Assets/RealmOfInk/Scenes/ShadowComparisonLab.unity";
        private const string Folder = "Assets/RealmOfInk/Shadow/Materials";

        [MenuItem("Realm of Ink/05/Create Missing ShadowLab")]
        public static void CreateMissing() => CreateLab(ScenePath, null);

        [MenuItem("Realm of Ink/05/Create Missing ShadowComparisonLab")]
        public static void CreateJoint()
        {
            // Optional project material. No dependency on the 03 assembly or shader name.
            Material selected = Selection.activeObject as Material;
            CreateLab(JointScenePath, selected != null && AssetDatabase.Contains(selected) ? selected : null);
        }

        private static void CreateLab(string scenePath, Material comparison)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ProjectBootstrap.CreateMissing();
            string project = Path.GetDirectoryName(Application.dataPath);
            if (File.Exists(Path.Combine(project, scenePath))) { Register(scenePath); return; }
            var previous = EditorSceneManager.GetSceneManagerSetup();
            bool restore = previous.Length > 0 && previous.All(item => !string.IsNullOrEmpty(item.path));
            try
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/RealmOfInk/Shadow", "Materials");
                Shader receiver = Shader.Find("RealmOfInk/Shadow/Validation Receiver");
                Shader caster = Shader.Find("Hidden/RealmOfInk/ShadowDepth");
                if (receiver == null || caster == null) throw new System.InvalidOperationException("Import shadow shaders first.");
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Material stone = GetMaterial("ShadowStone", receiver, new Color(.62f, .58f, .46f));
                Material brick = GetMaterial("ShadowBrick", receiver, new Color(.55f, .23f, .14f));
                Material jade = GetMaterial("ShadowJade", receiver, new Color(.15f, .40f, .31f));
                GameObject ground = Primitive(PrimitiveType.Cube, "Receiver", new Vector3(0, -.15f, 0), new Vector3(14, .3f, 14), stone);
                GameObject blocker = Primitive(PrimitiveType.Cube, "Moving occluder", new Vector3(0, 1.3f, 0), new Vector3(1.5f, 2.6f, 1.5f), brick);
                GameObject column = Primitive(PrimitiveType.Cylinder, "Column", new Vector3(-3, 1.8f, 1), new Vector3(1, 1.8f, 1), jade);
                GameObject arch = Primitive(PrimitiveType.Cube, "Lintel", new Vector3(-1.5f, 3.7f, 1), new Vector3(4, .45f, 1), brick);
                var sun = new GameObject("Independent shadow light").AddComponent<Light>();
                sun.type = LightType.Directional; sun.shadows = LightShadows.None;
                sun.intensity = 1.2f; sun.color = new Color(1, .88f, .68f);
                sun.transform.rotation = Quaternion.Euler(50, -30, 0);
                var map = new GameObject("Custom shadow provider").AddComponent<CustomShadowMap>();
                Transform centre = new GameObject("Light frustum centre").transform;
                centre.position = new Vector3(0, 1, 0);
                map.Configure(sun, centre, new[] { ground.GetComponent<Renderer>(), blocker.GetComponent<Renderer>(), column.GetComponent<Renderer>(), arch.GetComponent<Renderer>() }, caster);
                Shader previewShader = Shader.Find("Hidden/RealmOfInk/DepthPreview");
                if (previewShader == null) throw new System.InvalidOperationException("Depth preview shader missing.");
                Material preview = GetMaterial("DepthPreview", previewShader, Color.white);
                map.gameObject.AddComponent<ShadowLabControls>().Configure(map, blocker.transform, preview,
                    ground.GetComponent<Renderer>(), comparison);
                var camera = new GameObject("Main Camera").AddComponent<Camera>();
                camera.tag = "MainCamera"; camera.transform.position = new Vector3(10, 9, -12);
                camera.transform.LookAt(new Vector3(0, 1, 0));
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.09f, .15f, .13f);
                camera.nearClipPlane = .1f; camera.farClipPlane = 80;
                camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                camera.gameObject.AddComponent<AudioListener>();
                if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new IOException(scenePath + " save failed.");
                AssetDatabase.SaveAssets(); Register(scenePath);
                Debug.Log("Realm of Ink: open " + scenePath + " and press Play.");
            }
            finally { if (restore) EditorSceneManager.RestoreSceneManagerSetup(previous); }
        }

        private static void Register(string scenePath)
        {
            if (!EditorBuildSettings.scenes.Any(item => item.path == scenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[] { new EditorBuildSettingsScene(scenePath, true) }).ToArray();
        }
        private static Material GetMaterial(string name, Shader shader, Color color)
        {
            string path = Folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path); return material;
        }
        private static GameObject Primitive(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(type); item.name = name;
            item.transform.position = position; item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material; return item;
        }
    }
}
