using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Geometry
{
    public sealed class GeometryLabSwitcher : MonoBehaviour
    {
        private GameObject primitives;
        private GameObject primitiveCamera;
        private GameObject courtyard;
        private GameObject courtyardCamera;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != "Assets/RealmOfInk/Scenes/GeometryLab.unity") return;

            // Inactive demo objects must also be available on the first switch.
            var roots = scene.GetRootGameObjects();
            var controller = new GameObject("GeometryLabSwitcher");
            SceneManager.MoveGameObjectToScene(controller, scene);
            var demo = controller.AddComponent<GeometryLabSwitcher>();
            demo.primitives = Array.Find(roots, obj => obj.GetComponent<GeometryLabDemo>());
            demo.primitiveCamera = Array.Find(roots, obj => obj.name == "Main Camera");
            demo.courtyard = Array.Find(roots, obj => obj.name == "Courtyard");
            demo.courtyardCamera = Array.Find(roots, obj => obj.name == "CourtyardCamera");
            if (!demo.primitives || !demo.primitiveCamera || !demo.courtyard || !demo.courtyardCamera)
            {
                Debug.LogError("GeometryLab needs a demo cube, Main Camera, Courtyard and CourtyardCamera.");
                demo.enabled = false;
                return;
            }
            demo.ShowPrimitives(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                ShowPrimitives(true);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                ShowPrimitives(false);
        }

        private void ShowPrimitives(bool show)
        {
            var previousCamera = show ? courtyardCamera : primitiveCamera;
            var nextCamera = show ? primitiveCamera : courtyardCamera;
            previousCamera.SetActive(false);
            courtyard.SetActive(!show);
            primitives.SetActive(show);
            nextCamera.SetActive(true);
        }
    }
}
