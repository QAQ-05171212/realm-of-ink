using NUnit.Framework;
using UnityEngine;

namespace RealmOfInk.Shadow.Tests
{
    public class ShadowProjectionTests
    {
        [TestCase(0, 0, 0)] [TestCase(4, 3, 2)] [TestCase(-7, 2, 5)]
        public void LightFrustumMapsToCanonicalTexture(float x, float y, float z)
        {
            Vector3 origin = new Vector3(x, y, z);
            Quaternion rotation = Quaternion.Euler(35, 42, 0);
            Matrix4x4 localToWorld = Matrix4x4.TRS(origin, rotation, Vector3.one);
            Matrix4x4 view = ShadowMath.View(origin, rotation);
            Matrix4x4 texture = ShadowMath.TextureMatrix(view, ShadowMath.Projection(4, 1, 21));
            Assert.That(Vector3.Distance(texture.MultiplyPoint(localToWorld.MultiplyPoint(new Vector3(0, 0, 1))), new Vector3(.5f, .5f, 0)), Is.LessThan(.00001f));
            Assert.That(Vector3.Distance(texture.MultiplyPoint(localToWorld.MultiplyPoint(new Vector3(4, -4, 21))), new Vector3(1, 0, 1)), Is.LessThan(.00001f));
            Assert.That(Vector3.Distance(texture.MultiplyPoint(localToWorld.MultiplyPoint(new Vector3(-4, 4, 11))), new Vector3(0, 1, .5f)), Is.LessThan(.00001f));
            var root = new GameObject("Reference light camera");
            try
            {
                Camera reference = root.AddComponent<Camera>();
                root.transform.SetPositionAndRotation(origin, rotation);
                reference.orthographic = true; reference.orthographicSize = 4; reference.aspect = 1;
                reference.nearClipPlane = 1; reference.farClipPlane = 21;
                Vector3 point = localToWorld.MultiplyPoint(new Vector3(1, 2, 6));
                Vector3 custom = texture.MultiplyPoint(point), expected = reference.WorldToViewportPoint(point);
                Assert.That(custom.x, Is.EqualTo(expected.x).Within(.00001f));
                Assert.That(custom.y, Is.EqualTo(expected.y).Within(.00001f));
                Assert.That(custom.z, Is.EqualTo((expected.z - 1) / 20).Within(.00001f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ComparisonUsesSameReceiverAndRestoresItsMaterial()
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var renderer = target.GetComponent<Renderer>();
            var controls = target.AddComponent<ShadowLabControls>();
            var original = renderer.sharedMaterial;
            var comparison = new Material(original);
            try
            {
                Assert.That(controls.SetComparison(true), Is.False);
                controls.Configure(null, null, null, renderer, comparison);
                Assert.That(controls.SetComparison(true), Is.True);
                Assert.That(renderer.sharedMaterial, Is.SameAs(comparison));
                controls.SetComparison(true);
                controls.SetComparison(false);
                Assert.That(renderer.sharedMaterial, Is.SameAs(original));
            }
            finally { Object.DestroyImmediate(target); Object.DestroyImmediate(comparison); }
        }

        [TestCase(0, 1, 10)] [TestCase(1, 0, 10)] [TestCase(1, 3, 2)]
        [TestCase(float.NaN, 1, 10)] [TestCase(1, 1, float.PositiveInfinity)]
        public void DegenerateFrustumIsRejected(float extent, float near, float far)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ShadowMath.Projection(extent, near, far));
        }
    }
}
