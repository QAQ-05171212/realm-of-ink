using System;
using System.Collections.Generic;
using System.IO;
using RealmOfInk.Space;
using RealmOfInk.Spatial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Editor
{
    public static class ProjectBootstrap
    {
        public const string JourneyScene="Assets/RealmOfInk/Combat/CombatJourney.unity";
        public const string MainScene="Assets/RealmOfInk/Scenes/MainGame.unity";
        public const string LabScene="Assets/RealmOfInk/Scenes/SpaceLab.unity";
        private const string Settings="Assets/RealmOfInk/Settings";

        [MenuItem("Realm of Ink/Create Missing Project Assets")]
        public static void CreateMissing()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            bool restoreScenes = previous.Length > 0 && Array.TrueForAll(previous, entry => !string.IsNullOrEmpty(entry.path));
            if (!AssetDatabase.IsValidFolder(Settings)) AssetDatabase.CreateFolder("Assets/RealmOfInk", "Settings");
            try
            {
                ConfigurePipeline();
                var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Settings+"/RealmRenderer.asset");
                if(renderer && !renderer.postProcessData)
                {
                    const string path="Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
                    renderer.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>(path);
                    if(!renderer.postProcessData) throw new InvalidOperationException("Missing URP post-processing resources");
                    EditorUtility.SetDirty(renderer);
                }
                bool needsMain = !SceneExists(MainScene);
                bool needsLab = !SceneExists(LabScene);
                if (needsMain) CreateScene(MainScene, false);
                if (needsLab) CreateScene(LabScene, true);
                RegisterBuildScenes();
                if (!restoreScenes && (needsMain || needsLab)) EditorSceneManager.OpenScene(MainScene);
                AssetDatabase.SaveAssets();
                Debug.Log("Realm of Ink: project assets ready.");
            }
            finally
            {
                if (restoreScenes) EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        private static bool SceneExists(string assetPath)
        {
            string projectPath = Path.GetDirectoryName(Application.dataPath);
            return File.Exists(Path.Combine(projectPath, assetPath));
        }

        private static void RegisterBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(JourneyScene, true),
                new EditorBuildSettingsScene(MainScene, true),
                new EditorBuildSettingsScene(LabScene, true)
            };
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.path != JourneyScene && scene.path != MainScene && scene.path != LabScene)
                    scenes.Add(scene);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ConfigurePipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset) return;
            if (GraphicsSettings.defaultRenderPipeline != null)
                throw new InvalidOperationException("Set the project render pipeline to URP before preparing scenes.");
            string path=Settings+"/RealmPipeline.asset";
            UniversalRenderPipelineAsset pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                string rendererPath=Settings+"/RealmRenderer.asset";
                UniversalRendererData renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (renderer == null)
                {
                    renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer,rendererPath);
                }
                pipeline=UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline,path);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.productName = "Realm of Ink";
        }

        private static Material Material(string name, Color color)
        {
            string path=Settings+"/"+name+".mat";
            Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Import URP before generating project materials.");
            material=new Material(shader) {name=name};
            material.SetColor("_BaseColor",color);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        private static GameObject Primitive(PrimitiveType kind, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject item=GameObject.CreatePrimitive(kind);
            item.name=name;
            item.transform.position=position;
            item.transform.localScale=scale;
            item.GetComponent<Renderer>().sharedMaterial=material;
            return item;
        }

        private static void CreateScene(string path, bool lab)
        {
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Material stone=Material("GrayboxStone",new Color(0.62f,0.61f,0.55f));
            Material brick=Material("GrayboxBrick",new Color(0.42f,0.20f,0.16f));
            Material jade=Material("GrayboxJade",new Color(0.18f,0.35f,0.28f));
            GameObject player = null, gate = null, seal = null;
            Primitive(PrimitiveType.Plane,"Ground",Vector3.zero,new Vector3(2,1,2),stone);
            if (lab)
            {
                for (int i = -2; i <= 2; ++i)
                {
                    Vector3 position = new Vector3(2 * i, 0.03f, 2);
                    Primitive(PrimitiveType.Cube, "Calibration_" + i, position, new Vector3(0.36f, 0.06f, 0.36f), brick);
                }
            }
            else
            {
                player = Primitive(PrimitiveType.Capsule, "PlayerStub", new Vector3(0, 0.9f, CourtyardFlow.Spawn.Y), new Vector3(.58f, .89f, .58f), jade);
                player.layer = 2; // Ignore Raycast: the third-person camera does not collide with its own target.
                gate = Primitive(PrimitiveType.Cube, "GateStub", new Vector3(0, 1.13f, CourtyardFlow.GateZ), new Vector3(2.86f, 2.26f, .34f), brick);
                seal = Primitive(PrimitiveType.Cylinder, "SealStub", new Vector3(0, .085f, CourtyardFlow.Seal.Y), new Vector3(1.42f, .09f, 1.42f), jade);
                Primitive(PrimitiveType.Cylinder, "ExitStub", new Vector3(0, .07f, CourtyardFlow.FinishZ), new Vector3(2.1f, .07f, 2.1f), jade);
                foreach (float sign in new[] { -1f, 1f })
                {
                    Primitive(PrimitiveType.Cube, "WallStub", new Vector3(sign * 4.45f, .75f, .45f), new Vector3(.36f, 1.5f, 16.2f), stone);
                    Primitive(PrimitiveType.Cube, "GateFrameStub", new Vector3(sign * 2.94f, .92f, CourtyardFlow.GateZ), new Vector3(3.02f, 1.84f, .45f), brick);
                }
                Primitive(PrimitiveType.Cube, "GateLintelStub", new Vector3(0, 2.39f, CourtyardFlow.GateZ), new Vector3(3.45f, .28f, .72f), jade);
            }
            GameObject lightObject=new GameObject("GrayboxLight");
            Light light=lightObject.AddComponent<Light>();
            light.type=LightType.Directional;
            light.intensity=1.2f;
            light.shadows=LightShadows.None;
            lightObject.transform.rotation=Quaternion.Euler(45,-30,0);
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(0.35f,0.35f,0.35f);
            GameObject cameraObject=new GameObject("Main Camera");
            cameraObject.tag="MainCamera";
            Camera camera=cameraObject.AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(0.88f,0.87f,0.82f);
            camera.nearClipPlane=0.3f;
            camera.farClipPlane=80;
            camera.fieldOfView=57;
            camera.orthographicSize=8;
            cameraObject.transform.position=new Vector3(0,9,-12);
            cameraObject.transform.LookAt(new Vector3(0,0,2));
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<UniversalAdditionalCameraData>();
            var picker = cameraObject.AddComponent<SpacePickerComponent>();
            if (lab)
            {
                var marker = Primitive(PrimitiveType.Sphere, "IntersectionMarker", Vector3.zero, 0.22f * Vector3.one, jade);
                UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
                marker.SetActive(false);
                cameraObject.AddComponent<SpaceLabPresenter>().SetMarker(marker.transform);
            }
            else
            {
                var orbit = cameraObject.AddComponent<OrbitCamera>();
                var driver = new GameObject("CourtyardTrial").AddComponent<CourtyardTrialDriver>();
                driver.Configure(player.transform, gate, seal.GetComponent<Renderer>(), orbit, picker);
            }
            if (!EditorSceneManager.SaveScene(scene,path)) throw new IOException("Scene save failed: "+path);
        }
    }
}
