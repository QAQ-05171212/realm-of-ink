using NUnit.Framework;
using RealmOfInk.Shared;
using RealmOfInk.NPR.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.NPR.Tests
{
    public sealed class NprIntegrationTests
    {
        [Test]
        public void TransitionKeepsBothSettingsAndLegacyMaterials()
        {
            var root = new GameObject("NPR transition test");
            var settings = ScriptableObject.CreateInstance<InkRenderSettings>();
            var shader = Shader.Find("RealmOfInk/NPR/InkWashBasic");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try
            {
                var visual = root.AddComponent<InkWorldVisual>();
                var data = new SerializedObject(visual);
                data.FindProperty("settings").objectReferenceValue = settings;
                var targets = data.FindProperty("targetMaterials");
                targets.arraySize = 1;
                targets.GetArrayElementAtIndex(0).objectReferenceValue = material;
                data.ApplyModifiedPropertiesWithoutUndo();
                foreach (bool reverse in new[] { false, true })
                    foreach (float p in new[] { 0f, .5f, 1f })
                    {
                        var origin = new Vector3(1, 2, 3);
                        visual.SetTransition(new WorldTransition {
                            From = reverse ? WorldKind.Ink : WorldKind.Reality,
                            Target = reverse ? WorldKind.Reality : WorldKind.Ink,
                            Progress = p, Origin = origin
                        });
                        float expected = reverse ? 1-p : p;
                        Assert.That(settings.inkTransition, Is.EqualTo(expected));
                        Assert.That(material.GetFloat("_InkTransition"), Is.EqualTo(expected));
                        Assert.That(settings.transitionOrigin, Is.EqualTo(origin));
                    }
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(settings); Object.DestroyImmediate(material); }
        }

        [Test]
        public void CompositeTextureIsOwnedByRenderGraph()
        {
            var shader = Shader.Find("RealmOfInk/InkComposite");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try { Assert.That(material.HasProperty("_InkTexture"), Is.False); }
            finally { Object.DestroyImmediate(material); }
        }

        [Test]
        public void MainGameKeepsRealitySurfaceMaterials()
        {
            var previous = SceneManager.GetActiveScene();
            const string path = "Assets/RealmOfInk/Scenes/MainGame.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                int checkedMaterials = 0;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                        foreach (var material in renderer.sharedMaterials)
                        {
                            if (material == null) continue;
                            Assert.That(material.shader.name, Is.Not.EqualTo("RealmOfInk/NPR/InkWashBasic"), renderer.name);
                            checkedMaterials++;
                        }
                Assert.That(checkedMaterials, Is.GreaterThanOrEqualTo(6));
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
    }
}
