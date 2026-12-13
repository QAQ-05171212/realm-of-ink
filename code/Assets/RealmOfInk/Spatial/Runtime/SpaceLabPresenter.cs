using UnityEngine;
using UnityEngine.SceneManagement;
using RealmOfInk.Space;

namespace RealmOfInk.Spatial
{
    [RequireComponent(typeof(SpacePickerComponent))]
    public sealed class SpaceLabPresenter : MonoBehaviour
    {
        private static readonly Rect Panel = new Rect(16, 16, 370, 190);
        [SerializeField] private Transform marker;
        private SpacePickerComponent picker;
        private Vector3 point;
        private bool hasPoint;
        private float directionError;
        private float pixelError;

        private void Awake() { picker=GetComponent<SpacePickerComponent>(); }

        public void SetMarker(Transform value) { marker = value; }

        private void Update()
        {
            Camera camera = picker.ViewCamera;
            if (Input.GetKeyDown(KeyCode.P))
            {
                camera.orthographic = !camera.orthographic;
                hasPoint = false;
                if (marker != null) marker.gameObject.SetActive(false);
            }
            if (!Input.GetMouseButtonDown(0)) return;
            Vector2 pixel = Input.mousePosition;
            if (Panel.Contains(new Vector2(pixel.x, Screen.height - pixel.y))) return;

            hasPoint = picker.TryDrawPoint(pixel, out point);
            if (marker != null)
            {
                marker.position = point;
                marker.gameObject.SetActive(hasPoint);
            }
            if (!hasPoint) return;

            ProjectedPoint customPoint = SpaceMath.Project(CameraSpace.ToMath(point),
                CameraSpace.View(camera), CameraSpace.Projection(camera), CameraSpace.Viewport(camera));
            Vector2 unityPoint = camera.WorldToScreenPoint(point);
            pixelError = Vector2.Distance(new Vector2(customPoint.Pixel.X, customPoint.Pixel.Y), unityPoint);
            Ray custom;
            if (picker.TryScreenRay(pixel,out custom))
            {
                Ray reference = camera.ScreenPointToRay(pixel);
                directionError=Vector3.Angle(custom.direction,reference.direction);
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(Panel,GUI.skin.box);
            GUILayout.Label("Realm of Ink | SpaceLab");
            GUILayout.Label("Click the ground to inspect world coordinates.");
            GUILayout.Label("P: perspective / orthographic");
            GUILayout.Label(hasPoint ? "World point: "+point.ToString("F3") : "Select a point on the drawing plane.");
            if (hasPoint)
            {
                GUILayout.Label("Projection difference: " + pixelError.ToString("F5") + " px");
                GUILayout.Label("Ray difference: " + directionError.ToString("F5") + " degrees");
            }
            if (GUILayout.Button("MainGame")) SceneManager.LoadScene("MainGame");
            GUILayout.EndArea();
        }

        private void OnDrawGizmos()
        {
            if (!hasPoint) return;
            Gizmos.color=Color.yellow;
            Gizmos.DrawSphere(point,0.12f);
            Gizmos.DrawLine(transform.position,point);
        }
    }
}
