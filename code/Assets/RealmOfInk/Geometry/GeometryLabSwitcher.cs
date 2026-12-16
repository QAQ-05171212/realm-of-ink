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
        private Vector3 overviewPosition;
        private Quaternion overviewRotation;
        private float overviewNear;
        private bool closeUp;
        private BrushViewer viewer;
        private GameObject brushCamera;
        private GameObject bridge;
        private GameObject bridgeCamera;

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
            demo.overviewNear = demo.courtyardCamera.GetComponent<Camera>().nearClipPlane;
            demo.overviewPosition = demo.courtyardCamera.transform.position;
            demo.overviewRotation = demo.courtyardCamera.transform.rotation;
            var hall = demo.courtyard.transform.Find("HuaishiHall");
            if (hall) hall.gameObject.AddComponent<HallPreview>();
            demo.courtyard.AddComponent<CampusLandscape>();
            demo.ShowView(2);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                ShowView(1);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                ShowView(2);
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                ShowView(3);
            else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
                ShowView(4);
            else if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5))
                ShowView(5);
            else if (courtyard.activeSelf && Input.GetKeyDown(KeyCode.H))
                ToggleHall();
        }

        private void ToggleHall()
        {
            closeUp = !closeUp;
            var camera = courtyardCamera.transform;
            // Clip the foreground gate only in the architectural close-up.
            courtyardCamera.GetComponent<Camera>().nearClipPlane = closeUp ? 6.2f : overviewNear;
            if (closeUp)
            {
                camera.position = new Vector3(0, 1.65f, -0.65f);
                camera.LookAt(new Vector3(0, 2.76f, 8));
            }
            else camera.SetPositionAndRotation(overviewPosition, overviewRotation);
        }

        private void CreateBridge()
        {
            bridge = new GameObject("ProceduralBridge");
            SceneManager.MoveGameObjectToScene(bridge, gameObject.scene);
            bridge.AddComponent<DrawFactory>();

            bridgeCamera = Instantiate(primitiveCamera);
            bridgeCamera.name = "BridgeCamera";
            SceneManager.MoveGameObjectToScene(bridgeCamera, gameObject.scene);
            bridgeCamera.transform.position = new Vector3(5, 6, -12);
            bridgeCamera.transform.LookAt(Vector3.up);
            var camera = bridgeCamera.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5;
            bridge.AddComponent<BridgeDrawing>().Initialize(camera);
        }

        private void ShowView(int view)
        {
            if (closeUp) ToggleHall();
            if (view == 3 && !bridge) CreateBridge();
            primitives.SetActive(view == 1);
            courtyard.SetActive(view == 2);
            if (bridge) bridge.SetActive(view == 3);

            bool brushMode = view == 4 || view == 5;
            if (brushMode && !viewer)
            {
                var root = new GameObject("BrushViewer");
                SceneManager.MoveGameObjectToScene(root, gameObject.scene);
                brushCamera = Instantiate(primitiveCamera);
                brushCamera.name = "BrushCamera";
                brushCamera.transform.SetParent(root.transform, false);
                viewer = root.AddComponent<BrushViewer>();
                viewer.Initialize(brushCamera.GetComponent<Camera>());
            }
            if (viewer)
            {
                viewer.gameObject.SetActive(brushMode);
                if (brushMode) viewer.Inspect(view == 5);
            }
            primitiveCamera.SetActive(view == 1);
            courtyardCamera.SetActive(view == 2);
            if (bridgeCamera) bridgeCamera.SetActive(view == 3);
            if (brushCamera) brushCamera.SetActive(brushMode);
        }
    }
}
