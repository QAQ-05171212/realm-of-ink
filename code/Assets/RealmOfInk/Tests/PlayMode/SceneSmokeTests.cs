using System.Collections;
using NUnit.Framework;
using RealmOfInk.Spatial;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RealmOfInk.Tests
{
    public sealed class SceneSmokeTests
    {
        [UnityTest]
        public IEnumerator MainGameAndSpaceLabLoad()
        {
            foreach (string scene in new[] {"MainGame","SpaceLab"})
            {
                Assert.That(Application.CanStreamedLevelBeLoaded(scene),Is.True,"Run ProjectBootstrap.CreateMissing first.");
                if (scene == "MainGame")
                    LogAssert.Expect(LogType.Log, "Realm of Ink: MainGame ready.");
                yield return SceneManager.LoadSceneAsync(scene);
                Assert.That(Camera.main,Is.Not.Null);
                Assert.That(GameObject.Find("Ground"),Is.Not.Null);
                Camera camera = Camera.main;
                var picker = camera.GetComponent<SpacePickerComponent>();
                Assert.That(picker, Is.Not.Null);
                if (scene == "SpaceLab")
                {
                    Assert.That(camera.GetComponent<SpaceLabPresenter>(), Is.Not.Null);
                    Assert.That(picker.TryDrawPoint(camera.pixelRect.center, out Vector3 point), Is.True);
                    Assert.That(point.y, Is.EqualTo(0).Within(0.001f));
                }
                else
                {
                    Assert.That(GameObject.Find("PlayerStub"), Is.Not.Null);
                    var trial = GameObject.Find("CourtyardTrial");
                    Assert.That(trial, Is.Not.Null);
                    Assert.That(trial.GetComponent<CourtyardTrialDriver>().ActiveWorld,
                        Is.EqualTo(RealmOfInk.Shared.WorldKind.Reality));
                }
                LogAssert.NoUnexpectedReceived();
            }
        }
    }
}
