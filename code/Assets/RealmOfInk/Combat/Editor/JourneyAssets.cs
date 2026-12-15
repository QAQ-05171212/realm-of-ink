using System.IO;
using RealmOfInk.Combat.Integration;
using RealmOfInk.Geometry;
using RealmOfInk.Spatial;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Combat.Editor
{
    public static class JourneyAssets
    {
        const string Folder="Assets/RealmOfInk/Combat/";
        public const string Path=Folder+"CombatJourney.unity";
        const string Main="Assets/RealmOfInk/Scenes/MainGame.unity";

        [MenuItem("Realm of Ink/Combat/Create missing journey")]
        public static void Create()
        {
            if(File.Exists(Path)) return;
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool extra=!Application.isBatchMode && !string.IsNullOrEmpty(SceneManager.GetActiveScene().path);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,extra?NewSceneMode.Additive:NewSceneMode.Single);
            try
            {
                var root=new GameObject("Combat Journey");
                SceneManager.MoveGameObjectToScene(root,scene);
                var host=root.AddComponent<CombatJourney>();
                host.campusPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RealmOfInk/Geometry/Prefabs/Courtyard.prefab");
                host.drawings=root.AddComponent<DrawFactory>();
                host.effectShader=Shader.Find("Universal Render Pipeline/Unlit");
                var stage=Studio.Joint(root.transform,"Kapok trial");
                var battle=stage.gameObject.AddComponent<CombatLab>();
                host.battle=battle;
                battle.pigment=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Pigment.shader");
                battle.student=Actor("Player",stage);
                battle.guardian=Actor("Boss",stage);
                battle.view=Studio.Joint(stage,"Trial camera").gameObject.AddComponent<Camera>();
                battle.view.tag="MainCamera";
                battle.view.clearFlags=CameraClearFlags.SolidColor;
                battle.view.backgroundColor=new Color(.98f,.88f,.74f);
                battle.view.fieldOfView=52;
                battle.view.nearClipPlane=.08f;
                battle.view.farClipPlane=80;
                host.picker=battle.view.gameObject.AddComponent<SpacePickerComponent>();
                stage.gameObject.SetActive(false);
                if(!host.effectShader || !host.campusPrefab || !battle.pigment ||
                   !EditorSceneManager.SaveScene(scene,Path)) throw new IOException("Incomplete journey assets");
            }
            finally { if(extra) EditorSceneManager.CloseScene(scene,true); }
        }

        static CombatRig Actor(string name,Transform parent)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+name+".prefab");
            return ((GameObject)PrefabUtility.InstantiatePrefab(source,parent)).GetComponent<CombatRig>();
        }

        public static void Windows()
        {
            Create();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{Path,Main}, target=BuildTarget.StandaloneWindows64,
                locationPathName="JourneyBuild/CombatJourney.exe",options=BuildOptions.StrictMode
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new IOException("CombatJourney build failed");
            Debug.Log("CombatJourney build succeeded: "+report.summary.totalSize);
        }
    }
}
