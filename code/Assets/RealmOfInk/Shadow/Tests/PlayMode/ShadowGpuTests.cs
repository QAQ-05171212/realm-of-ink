using System.Collections;
using NUnit.Framework;
using RealmOfInk.Shared;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RealmOfInk.Shadow.Tests
{
    public class ShadowGpuTests
    {
        private GameObject root;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (root != null) Object.Destroy(root);
            yield return null;
        }

        [UnityTest]
        public IEnumerator IndependentDepthUpdatesAndProviderLifecycle()
        {
            // The existing project Prepare command already creates SpaceLab.
            // Build our own fixture, without requiring generated ShadowLab assets in CI.
            Assert.That(Application.CanStreamedLevelBeLoaded("SpaceLab"), Is.True,
                "Run ProjectBootstrap.CreateMissing first.");
            Assert.That(SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat), Is.True);
            yield return SceneManager.LoadSceneAsync("SpaceLab");
            root = new GameObject("Shadow GPU test fixture");
            GameObject ground = Primitive(new Vector3(0, -.15f, 0), new Vector3(14, .3f, 14));
            GameObject blocker = Primitive(new Vector3(0, 1.3f, 0), new Vector3(1.5f, 2.6f, 1.5f));
            var source = new GameObject("Test shadow light").AddComponent<Light>();
            source.transform.SetParent(root.transform);
            source.type = LightType.Directional; source.shadows = LightShadows.None;
            source.transform.rotation = Quaternion.Euler(50, -30, 0);
            var focus = new GameObject("Test light centre").transform;
            focus.SetParent(root.transform); focus.position = new Vector3(0, 1, 0);
            var map = root.AddComponent<CustomShadowMap>();
            Shader caster = Shader.Find("Hidden/RealmOfInk/ShadowDepth");
            Assert.That(caster != null && caster.isSupported, Is.True);
            map.Configure(source, focus, new[] { ground.GetComponent<Renderer>(), blocker.GetComponent<Renderer>() }, caster);
            Physics.SyncTransforms();
            yield return null; yield return null;
            Assert.That(map.TryGetFrame(out ShadowFrame initial), Is.True);
            Assert.That(initial.DepthDirection, Is.EqualTo(ShadowDepthDirection.NearZeroFarOne));
            Assert.That(map.Source.shadows, Is.EqualTo(LightShadows.None));
            AssertDepthMatchesCollider(initial, map.Source.transform.forward);
            float before = ReadCentre(initial);
            blocker.transform.position += new Vector3(3, 0, 0);
            Physics.SyncTransforms();
            yield return null; yield return null;
            Assert.That(map.TryGetFrame(out ShadowFrame moved), Is.True);
            AssertDepthMatchesCollider(moved, map.Source.transform.forward);
            Assert.That(Mathf.Abs(ReadCentre(moved) - before), Is.GreaterThan(.01f));
            map.Source.transform.rotation = Quaternion.Euler(50, 80, 0);
            map.Bias = .005f; map.Resolution = 512;
            yield return null; yield return null;
            Assert.That(map.TryGetFrame(out ShadowFrame resized), Is.True);
            Assert.That(resized.DepthTexture.width, Is.EqualTo(512));
            Assert.That(resized.TexelSize.x, Is.EqualTo(1f / 512));
            Assert.That(resized.DepthBias, Is.EqualTo(.005f));
            Assert.That(resized.WorldToShadowTexture, Is.Not.EqualTo(initial.WorldToShadowTexture));
            map.enabled = false;
            Assert.That(map.TryGetFrame(out _), Is.False);
            Assert.That(Shader.GetGlobalFloat("_ROI_ShadowValid"), Is.Zero);
            map.enabled = true;
            yield return null; yield return null;
            Assert.That(map.TryGetFrame(out _), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        private GameObject Primitive(Vector3 position, Vector3 scale)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.transform.SetParent(root.transform);
            item.transform.position = position; item.transform.localScale = scale;
            item.layer = 30; // Restrict the independent collider reference to this fixture.
            item.GetComponent<Renderer>().sharedMaterial = GameObject.Find("Ground").GetComponent<Renderer>().sharedMaterial;
            return item;
        }

        private static void AssertDepthMatchesCollider(ShadowFrame frame, Vector3 forward)
        {
            int size = frame.DepthTexture.width;
            float uv = (size / 2 + .5f) / size;
            Vector3 origin = frame.WorldToShadowTexture.inverse.MultiplyPoint(new Vector3(uv, uv, 0));
            Assert.That(Physics.Raycast(origin, forward, out RaycastHit hit, 32, 1 << 30), Is.True);
            float expected = frame.WorldToShadowTexture.MultiplyPoint(hit.point).z;
            Assert.That(ReadCentre(frame), Is.EqualTo(expected).Within(.003f));
        }
        private static float ReadCentre(ShadowFrame frame)
        {
            RenderTexture previous = RenderTexture.active;
            var copy = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true);
            try
            {
                var texture = (RenderTexture)frame.DepthTexture;
                RenderTexture.active = texture;
                copy.ReadPixels(new Rect(texture.width / 2, texture.height / 2, 1, 1), 0, 0);
                copy.Apply(); return copy.GetPixel(0, 0).r;
            }
            finally { RenderTexture.active = previous; Object.Destroy(copy); }
        }
    }
}
