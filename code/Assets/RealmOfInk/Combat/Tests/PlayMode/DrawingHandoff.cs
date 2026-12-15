using System.Collections;
using NUnit.Framework;
using RealmOfInk.Geometry;
using RealmOfInk.Shared;
using RealmOfInk.Spatial;
using UnityEngine;
using UnityEngine.TestTools;

namespace RealmOfInk.Combat.Tests
{
    public sealed class DrawingHandoff
    {
        GameObject root;
        CombatLab lab;
        DrawFactory factory;

        [UnitySetUp]
        public IEnumerator Start()
        {
            root=new GameObject("DrawingHandoff");
            root.SetActive(false);
            lab=root.AddComponent<CombatLab>();
            lab.student=Studio.Joint(root.transform,"Player").gameObject.AddComponent<CombatRig>();
            lab.guardian=Studio.Joint(root.transform,"Boss").gameObject.AddComponent<CombatRig>();
            lab.guardian.guardian=true;
            lab.view=Studio.Joint(root.transform,"Projection").gameObject.AddComponent<Camera>();
            lab.view.nearClipPlane=.08f;
            lab.view.farClipPlane=80;
            lab.view.pixelRect=new Rect(0,0,800,600);
            lab.pigment=Shader.Find("RealmOfInk/Combat/Pigment");
            factory=root.AddComponent<DrawFactory>();
            lab.ConfigureDrawing(lab.view.gameObject.AddComponent<SpacePickerComponent>(),factory);
            root.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Stop()
        {
            Object.Destroy(root);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ProjectionCostAndReset()
        {
            Vector2 c=lab.view.pixelRect.center;
            Vector2 x=Vector2.right*65,y=Vector2.up*65;
            Assert.False(lab.SubmitStroke(new[]{c,c+x*.3f}));
            Assert.False(lab.SubmitStroke(new[]{c,new Vector2(-100,-100)}));
            Assert.AreEqual(100,lab.Fight.Ink);
            Assert.True(lab.SubmitStroke(new[]{c-x,c+x}));
            Assert.False(lab.SubmitStroke(new[]{c-x,c+x}));
            Assert.True(lab.SubmitStroke(new[]{c-x,c+y,c+x,c-y,c-x}));
            Assert.AreEqual(48,lab.Fight.Ink);
            Assert.AreEqual(2,lab.ProjectedStrokes);
            var sword=GameObject.Find("DrawnSword");
            var shield=GameObject.Find("DrawnShield");
            Assert.False(sword.GetComponent<Collider>().enabled);
            Assert.False(shield.GetComponent<Collider>().enabled);
            Assert.AreEqual(6,sword.GetComponent<MeshFilter>().sharedMesh.vertexCount);
            Assert.AreEqual(384,shield.GetComponent<MeshFilter>().sharedMesh.vertexCount);
            lab.Compare(true);
            Assert.False(sword.activeSelf);
            Assert.False(lab.SubmitStroke(new[]{c-x,c+x}));
            lab.Compare(false);
            lab.ResetTrial(false);
            Assert.AreEqual(100,lab.Fight.Ink);
            Assert.False(lab.HasDrawings);
            yield return null;
            Assert.True(!sword && !shield);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RejectionRetainsOwnershipAndMenuBlocksInput()
        {
            var points=new[]{Vector3.zero,Vector3.forward};
            Assert.True(factory.TryCreate(DrawKind.Sword,points,out var first));
            Assert.True(factory.TryCreate(DrawKind.Sword,points,out var second));
            lab.Mode=InputMode.Menu;
            Assert.False(lab.BindDrawing(first));
            lab.Mode=InputMode.Gameplay;
            Assert.True(lab.BindDrawing(first));
            Assert.False(lab.BindDrawing(second));
            Assert.AreEqual(78,lab.Fight.Ink);
            Assert.True(second.Root.activeSelf && second.Collider.enabled);
            Object.Destroy(second.Root);
            lab.Mode=InputMode.Menu;
            int step=lab.Steps;
            yield return null;
            Assert.AreEqual(step,lab.Steps);
            lab.Mode=InputMode.Gameplay;
            for(int i=0;i<100;i++) lab.Fight.Tick(default);
            yield return null;
            yield return null;
            Assert.True(!first.Root);
            Assert.False(lab.HasDrawings);
        }
    }
}
