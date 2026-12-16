using System.Collections;
using NUnit.Framework;
using RealmOfInk.Combat.Integration;
using RealmOfInk.Spatial;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RealmOfInk.Combat.Tests
{
    public sealed class JourneyEntryTests
    {
        [UnityTest]
        public IEnumerator PlayerEntryBuildsOneHeroAndASketchLandscape()
        {
            Assert.AreEqual("Assets/RealmOfInk/Combat/CombatJourney.unity", SceneUtility.GetScenePathByBuildIndex(0));
            yield return SceneManager.LoadSceneAsync(0);
            var journey = Object.FindFirstObjectByType<CombatJourney>();
            Assert.IsNotNull(journey);
            float deadline = Time.realtimeSinceStartup + 45;
            while (journey.State == CombatJourney.Phase.Loading && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(CombatJourney.Phase.Courtyard, journey.State);
            var trial = Object.FindFirstObjectByType<CourtyardTrialDriver>();
            var bridge = trial.GetComponent<CourtyardBridge>();
            Assert.IsTrue(trial.AwaitingAwakening);
            var rig = Object.FindFirstObjectByType<CombatRig>();
            Assert.IsNotNull(rig);
            Assert.IsNotNull(rig.transform.Find("Spine/Cloud wing"));
            Assert.IsNotNull(rig.transform.Find("Falling stars"));
            Assert.IsFalse(bridge.Built);
            Assert.IsNotNull(rig.transform.Find("Falling stars/Computer Science"));
            var plaza=rig.transform.Find("Falling stars");
            var crow=plaza.Find("Golden crow").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(17832,crow.triangles.Length/3);
            Assert.IsNotNull(plaza.Find("Kapok"));
            Assert.IsNotNull(plaza.Find("Bronze lotus"));
            Assert.IsFalse(plaza.Find("Rain reflection").GetComponent<Camera>().enabled);
            var block=new MaterialPropertyBlock();
            plaza.Find("Rain tiles").GetComponent<MeshRenderer>().GetPropertyBlock(block);
            Assert.IsNotNull(block.GetTexture("_Relief"));
            Assert.IsNotNull(block.GetTexture("_Occlusion"));
            Assert.Greater(rig.transform.Find("Spine/Head").GetComponent<MeshFilter>().sharedMesh.vertexCount,5000);
            var net = new SigilReader();
            Assert.AreEqual(1,net.Classify(new[]{Vector2.zero,Vector2.right*150,Vector2.up*150,Vector2.one*150}));
            Assert.AreEqual(2,net.Classify(new[]{Vector2.zero,new Vector2(75,150),Vector2.right*150}));
            var circle = new Vector2[25];
            for(int i=0;i<25;i++) circle[i]=new Vector2(Mathf.Sin(i*Mathf.PI/12),Mathf.Cos(i*Mathf.PI/12))*80;
            Assert.AreEqual(3,net.Classify(circle));
            Assert.AreEqual(0,net.Classify(new[]{Vector2.zero,Vector2.right*30,Vector2.right*90}));
            journey.ToggleView();
            yield return null;
            Assert.IsTrue(journey.FirstPerson);
            Assert.IsFalse(rig.transform.Find("Spine").gameObject.activeSelf);
            Assert.IsTrue(rig.transform.Find("Falling stars").gameObject.activeSelf);
            var orbit = Object.FindFirstObjectByType<OrbitCamera>();
            Assert.Less(Vector3.Distance(orbit.transform.position, trial.PlayerAnchor.position + Vector3.up*160.82f),.01f);
            Assert.AreEqual(75,trial.View.fieldOfView);
            var hands=trial.View.transform.Find("First person");
            Assert.IsTrue(hands.Find("Seal hand").gameObject.activeInHierarchy);
            Assert.Greater(hands.Find("Brush hand").GetComponent<MeshFilter>().sharedMesh.vertexCount,1000);
            Vector3 initial=trial.View.transform.forward;
            orbit.Turn(9,7);
            yield return null;
            Assert.Greater(trial.View.transform.forward.x,initial.x+.2f);
            Assert.Greater(trial.View.transform.forward.y,initial.y+.15f);
            orbit.Turn(-9,-7);
            journey.ToggleView();
            Assert.IsFalse(hands.gameObject.activeSelf);
            Assert.IsTrue(rig.transform.Find("Spine").gameObject.activeSelf);
            Assert.IsFalse(orbit.FirstPerson);
            journey.StartDemo();
            while (!bridge.Built && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(trial.AwaitingAwakening);
            // ToggleView snaps immediately. During autoplay the next Update moves the
            // anchor before LateUpdate places the camera for that next frame.
            journey.ToggleView();
            Assert.Less(Vector3.Distance(orbit.transform.position, trial.PlayerAnchor.position + Vector3.up*.82f),.01f);
            journey.ToggleView();
            Assert.IsTrue(bridge.Built);
            Assert.Greater(bridge.Vertices, 0);
            Assert.Greater(bridge.Triangles, 0);
            var horizon = GameObject.Find("Sketch horizon").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(291, horizon.vertexCount);
            Assert.AreEqual(384, horizon.triangles.Length / 3);
            Assert.AreEqual(1, Camera.allCamerasCount);
            yield return SceneManager.LoadSceneAsync("SpaceLab");
        }
    }
}
