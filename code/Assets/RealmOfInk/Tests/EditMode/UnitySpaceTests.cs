using System;
using System.Collections.Generic;
using NUnit.Framework;
using RealmOfInk.Space;
using RealmOfInk.Spatial;
using UnityEngine;
using N = System.Numerics;

namespace RealmOfInk.Tests
{
    public sealed class UnitySpaceTests
    {
        public static IEnumerable<TestCaseData> Cases()
        {
            foreach (var item in SpaceCases.All()) yield return new TestCaseData(item.Value).SetName(item.Key);
        }

        [TestCaseSource("Cases")]
        public void Algorithms(Action action) { action(); }

        [TestCase(false)]
        [TestCase(true)]
        public void ProjectionAndRayMatchUnity(bool orthographic)
        {
            GameObject root=new GameObject("ReferenceCamera");
            var surface=new RenderTexture(960,720,16);
            try
            {
                Camera camera=root.AddComponent<Camera>();
                camera.targetTexture=surface;
                camera.usePhysicalProperties=false;
                camera.orthographic=orthographic;
                camera.orthographicSize=6;
                camera.fieldOfView=57;
                camera.nearClipPlane=0.3f;
                camera.farClipPlane=80;
                camera.pixelRect=new Rect(40,20,800,600);
                camera.aspect=4f/3;
                root.transform.SetPositionAndRotation(new Vector3(3,2,-4),Quaternion.Euler(10,25,0));
                N.Matrix4x4 view=CameraSpace.View(camera), projection=CameraSpace.Projection(camera);
                for (int i=0; i<100; ++i)
                {
                    Vector3 world=root.transform.TransformPoint(new Vector3((i%10-4.5f)*0.3f,(i/10-4.5f)*0.2f,8+i*0.1f));
                    ProjectedPoint custom=SpaceMath.Project(CameraSpace.ToMath(world),view,projection,CameraSpace.Viewport(camera));
                    Vector3 reference=camera.WorldToScreenPoint(world);
                    Assert.That(Vector2.Distance(new Vector2(custom.Pixel.X,custom.Pixel.Y),reference),Is.LessThan(0.01f));
                }
                SpacePickerComponent picker=root.AddComponent<SpacePickerComponent>();
                foreach (Vector2 pixel in new[] {new Vector2(440,320),new Vector2(40,20),new Vector2(840,620)})
                {
                    Ray ray;
                    Assert.That(picker.TryScreenRay(pixel,out ray),Is.True,
                        $"pixel={pixel} viewport={camera.pixelRect} size={camera.pixelWidth}x{camera.pixelHeight}");
                    Ray reference=camera.ScreenPointToRay(pixel);
                    Assert.That(Vector3.Distance(ray.origin,reference.origin),Is.LessThan(0.001f));
                    Assert.That(Vector3.Distance(ray.direction,reference.direction),Is.LessThan(0.001f));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(surface); }
        }

        [Test]
        public void ModelMatchesUnityTrs()
        {
            Vector3 position=new Vector3(3,2,1), scale=new Vector3(-2,3,4);
            Quaternion q=Quaternion.Euler(23,45,67);
            N.Matrix4x4 m=SpaceMath.Model(CameraSpace.ToMath(position),new N.Quaternion(q.x,q.y,q.z,q.w),CameraSpace.ToMath(scale));
            Vector3 p=new Vector3(2,1,-3);
            N.Vector4 custom=SpaceMath.Transform(m,new N.Vector4(CameraSpace.ToMath(p),1));
            Assert.That(Vector3.Distance(new Vector3(custom.X,custom.Y,custom.Z),Matrix4x4.TRS(position,q,scale).MultiplyPoint3x4(p)),Is.LessThan(0.001f));
        }
    }
}
