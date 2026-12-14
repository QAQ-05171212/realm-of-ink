using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Combat.Editor
{
    public static class CombatAssets
    {
        const string Folder="Assets/RealmOfInk/Combat/";
        const string ScenePath=Folder+"CombatLab.unity";

        static CombatRig Rig(string name,bool boss)
        {
            string path=Folder+name+".prefab";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!prefab)
            {
                var root=new GameObject(name);
                root.AddComponent<CombatRig>().guardian=boss;
                prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
                Object.DestroyImmediate(root);
            }
            return prefab.GetComponent<CombatRig>();
        }

        [MenuItem("Realm of Ink/Combat/Create missing lab assets")]
        public static void Create()
        {
            if(File.Exists(ScenePath))
            {
                Rig("Player",false);
                Rig("Boss",true);
                return;
            }
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool additive=!Application.isBatchMode && !string.IsNullOrEmpty(SceneManager.GetActiveScene().path);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,additive?NewSceneMode.Additive:NewSceneMode.Single);
            try
            {
                var hero=Rig("Player",false);
                var boss=Rig("Boss",true);
                var root=new GameObject("Kapok trial");
                SceneManager.MoveGameObjectToScene(root,scene);
                var lab=root.AddComponent<CombatLab>();
                lab.pigment=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Pigment.shader");
                lab.student=((GameObject)PrefabUtility.InstantiatePrefab(hero.gameObject,root.transform)).GetComponent<CombatRig>();
                lab.guardian=((GameObject)PrefabUtility.InstantiatePrefab(boss.gameObject,root.transform)).GetComponent<CombatRig>();
                lab.view=Studio.Joint(root.transform,"Lab camera").gameObject.AddComponent<Camera>();
                lab.view.tag="MainCamera";
                lab.view.clearFlags=CameraClearFlags.SolidColor;
                lab.view.backgroundColor=new Color(.98f,.88f,.74f);
                lab.view.fieldOfView=52;
                lab.view.nearClipPlane=.08f;
                if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException(ScenePath);
            }
            finally { if(additive) EditorSceneManager.CloseScene(scene,true); }
            AssetDatabase.SaveAssets();
        }

        public static void Windows()
        {
            Create();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{ScenePath}, target=BuildTarget.StandaloneWindows64,
                locationPathName="Build/CombatLab.exe",options=BuildOptions.StrictMode
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new IOException("Combat build failed");
            Debug.Log("CombatLab build succeeded: "+report.summary.totalSize);
        }
    }
}
