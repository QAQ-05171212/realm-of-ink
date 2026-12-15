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
        private RenderTexture receiverTarget;
        private Material receiverMaterial;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (root != null) Object.Destroy(root);
            yield return null;
            if (receiverTarget != null) Object.Destroy(receiverTarget);
            if (receiverMaterial != null) Object.Destroy(receiverMaterial);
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
            var floor = ground.GetComponent<Renderer>();
            var obstacle = blocker.GetComponent<Renderer>();
            map.Configure(source, focus, new[] { floor }, caster);
            Assert.That(map.RegisterCaster(obstacle), Is.True);
            Assert.That(map.RegisterCaster(obstacle), Is.False);
            Assert.That(map.RegisterCaster(null), Is.False);
            IShadowProvider consumer = map;
            Assert.That(consumer.TryGetFrame(out _), Is.False);

            // Read an actual receiver pixel on the ground, beyond the cube footprint.
            // The light ray through the cube at y=1.9 hits this point.
            Vector3 ray = source.transform.forward;
            Vector3 probe = Vector3.up * 1.9f - ray * (1.9f / ray.y);
            var camera = new GameObject("Receiver pixel probe").AddComponent<Camera>();
            camera.transform.SetParent(root.transform);
            camera.transform.SetPositionAndRotation(probe + Vector3.up * 6, Quaternion.Euler(90, 0, 0));
            camera.orthographic = true; camera.orthographicSize = .25f;
            camera.cullingMask = 1 << 30;
            receiverTarget = new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            camera.targetTexture = receiverTarget;
            Shader receiver = Shader.Find("RealmOfInk/Shadow/Validation Receiver");
            Assert.That(receiver != null && receiver.isSupported, Is.True);
            receiverMaterial = new Material(receiver);
            floor.sharedMaterial = receiverMaterial;
            Physics.SyncTransforms();
            yield return null; yield return null;
            Assert.That(consumer.TryGetFrame(out ShadowFrame initial), Is.True);
            Assert.That(map.DrawCount, Is.EqualTo(2));
            Assert.That(initial.DepthDirection, Is.EqualTo(ShadowDepthDirection.NearZeroFarOne));
            Assert.That(map.Source.shadows, Is.EqualTo(LightShadows.None));
            AssertDepthMatchesCollider(initial, map.Source.transform.forward);
            float before = ReadCentre((RenderTexture)initial.DepthTexture);
            float dark = ReadCentre(receiverTarget);
            Assert.That(dark, Is.GreaterThan(.02f), "Ambient light must survive occlusion.");
            map.BypassSampling = true;
            yield return null; yield return null;
            Assert.That(ReadCentre(receiverTarget), Is.GreaterThan(dark + .15f));
            Assert.That(consumer.TryGetFrame(out ShadowFrame bypassed), Is.True);
            Assert.That(ReadCentre((RenderTexture)bypassed.DepthTexture), Is.EqualTo(before).Within(.001f));
            map.BypassSampling = false;
            Assert.That(map.UnregisterCaster(obstacle), Is.True);
            Assert.That(map.UnregisterCaster(obstacle), Is.False);
            yield return null; yield return null;
            Assert.That(map.DrawCount, Is.EqualTo(1));
            Assert.That(ReadCentre(receiverTarget), Is.GreaterThan(dark + .15f));
            Assert.That(map.RegisterCaster(obstacle), Is.True);
            yield return null; yield return null;
            Assert.That(ReadCentre(receiverTarget), Is.EqualTo(dark).Within(.03f));
            blocker.transform.position += new Vector3(3, 0, 0);
            Physics.SyncTransforms();
            yield return null; yield return null;
            Assert.That(map.TryGetFrame(out ShadowFrame moved), Is.True);
            AssertDepthMatchesCollider(moved, map.Source.transform.forward);
            Assert.That(Mathf.Abs(ReadCentre((RenderTexture)moved.DepthTexture) - before), Is.GreaterThan(.01f));
            Assert.That(ReadCentre(receiverTarget), Is.GreaterThan(dark + .15f));
            map.Source.transform.rotation = Quaternion.Euler(50, 80, 0);
            map.Bias = .005f; map.Resolution = 512;
            yield return null; yield return null;
            Assert.That(map.TryGetFrame(out ShadowFrame resized), Is.True);
            Assert.That(resized.DepthTexture.width, Is.EqualTo(512));
            Assert.That(resized.TexelSize.x, Is.EqualTo(1f / 512));
            Assert.That(resized.DepthBias, Is.EqualTo(.005f));
            Assert.That(resized.WorldToShadowTexture, Is.Not.EqualTo(initial.WorldToShadowTexture));
            AssertDepthMatchesCollider(resized, map.Source.transform.forward);
            Assert.That(Vector3.Distance(resized.WorldToShadowTexture.MultiplyPoint(focus.position),
                Vector3.one * .5f), Is.LessThan(.00001f));
            source.enabled = false;
            yield return null; yield return null;
            Assert.That(consumer.TryGetFrame(out ShadowFrame missing), Is.False);
            Assert.That(missing.DepthTexture, Is.Null);
            Assert.That(Shader.GetGlobalFloat("_ROI_ShadowValid"), Is.Zero);
            Assert.That(Shader.GetGlobalVector("_ROI_ShadowLightDirection"), Is.EqualTo(Vector4.zero));
            Assert.That(Shader.GetGlobalColor("_ROI_ShadowLightColor"), Is.EqualTo(Color.clear));
            Assert.That(ReadCentre(receiverTarget), Is.EqualTo(dark).Within(.03f), "Ambient only when the light is off.");
            source.enabled = true;
            yield return null; yield return null;
            Assert.That(consumer.TryGetFrame(out _), Is.True);
            Assert.That(ReadCentre(receiverTarget), Is.GreaterThan(dark + .15f));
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
            CheckPixel(size / 2, size / 2);
            // Two off-centre samples catch a vertically mirrored render target.
            CheckPixel(size * 3 / 8, size * 3 / 8);
            CheckPixel(size * 3 / 8, size * 5 / 8);
            void CheckPixel(int x, int y)
            {
                var uv = new Vector3((x + .5f) / size, (y + .5f) / size, 0);
                Vector3 origin = frame.WorldToShadowTexture.inverse.MultiplyPoint(uv);
                Assert.That(Physics.Raycast(origin, forward, out RaycastHit hit, 32, 1 << 30), Is.True);
                float expected = frame.WorldToShadowTexture.MultiplyPoint(hit.point).z;
                Assert.That(ReadPixel((RenderTexture)frame.DepthTexture, x, y),
                    Is.EqualTo(expected).Within(.003f), $"Depth at texel {x}, {y}");
            }
        }
        private static float ReadCentre(RenderTexture texture) => ReadPixel(texture, texture.width / 2, texture.height / 2);

        private static float ReadPixel(RenderTexture texture, int x, int y)
        {
            RenderTexture previous = RenderTexture.active;
            var format = texture.format == RenderTextureFormat.RFloat ? TextureFormat.RFloat : TextureFormat.RGBA32;
            var copy = new Texture2D(1, 1, format, false, true);
            try
            {
                RenderTexture.active = texture;
                copy.ReadPixels(new Rect(x, y, 1, 1), 0, 0);
                copy.Apply(); return copy.GetPixel(0, 0).r;
            }
            finally { RenderTexture.active = previous; Object.Destroy(copy); }
        }
    }
}
