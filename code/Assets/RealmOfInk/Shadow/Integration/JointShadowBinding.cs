using RealmOfInk.Lighting;
using UnityEngine;
using UnityEngine.SceneManagement;

// The scene references the two providers, but this assembly starts only via Install.
[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace RealmOfInk.Shadow.Integration
{
    // Only bind existing 03/05 pairs. Never replace level materials or add a second provider.
    [DisallowMultipleComponent]
    public sealed class JointShadowBinding : MonoBehaviour
    {
        private PhongLightController controller;
        private Light sun;
        private Material preview;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= BindScene;
            SceneManager.sceneLoaded += BindScene;
        }

        private static void BindScene(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "LightingShadowLab" && scene.name != "MainGame") return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var map = root.GetComponentInChildren<CustomShadowMap>(true);
                if (map == null || map.Source == null || map.GetComponent<JointShadowBinding>() != null) continue;
                var lighting = map.Source.GetComponent<PhongLightController>();
                if (lighting == null) continue;
                var binding = map.gameObject.AddComponent<JointShadowBinding>();
                binding.sun = map.Source;
                binding.controller = lighting;
                if (scene.name == "LightingShadowLab") binding.AddLabControls(map);
            }
        }

        private void AddLabControls(CustomShadowMap map)
        {
            if (map.GetComponent<ShadowLabControls>() != null) return;
            Transform cube = null;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.name == "PhongCube") { cube = root.transform; break; }

            // A Resources reference keeps the grayscale shader in the Windows player.
            Shader shader = Resources.Load<Shader>("DepthPreview");
            if (shader == null || !shader.isSupported || cube == null)
            {
                Debug.LogError("LightingShadowLab requires the DepthPreview shader and PhongCube.", this);
                return;
            }
            preview = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            var controls = gameObject.AddComponent<ShadowLabControls>();
            controls.Configure(map, cube, preview, externalLight: true);
        }

        private void LateUpdate()
        {
            if (controller == null || !controller.isActiveAndEnabled || sun == null) return;
            // 03 writes the surface-to-light vector in Update. Keep its exact
            // fallback and rotate the shadow camera before beginCameraRendering.
            var toLight = controller.lightDirection;
            var forward = toLight.sqrMagnitude > 1e-6f ? -toLight.normalized : Vector3.down;
            Transform t = sun.transform;
            if ((t.forward - forward).sqrMagnitude > 1e-12f)
                t.rotation = Quaternion.FromToRotation(t.forward, forward) * t.rotation;
        }

        private void OnDestroy()
        {
            if (preview != null) Destroy(preview);
        }
    }
}
