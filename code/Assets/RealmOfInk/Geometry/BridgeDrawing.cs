using RealmOfInk.Shared;
using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Geometry
{
    public sealed class BridgeDrawing : MonoBehaviour
    {
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly Plane ground = new Plane(Vector3.up, Vector3.zero);
        private Camera view;
        private ProceduralBridge bridge;
        private IDrawFactory factory;
        private LineRenderer preview;
        private Material ink;
        private bool drawing;

        public void Initialize(Camera camera)
        {
            view = camera;
            factory = GetComponent<IDrawFactory>();
            var initial = new GameObject("BridgeMesh");
            initial.transform.SetParent(transform, false);
            bridge = initial.AddComponent<ProceduralBridge>();
            initial.AddComponent<BridgeTimber>().allowToggle = true;
            var stroke = new GameObject("StrokePreview");
            stroke.transform.SetParent(transform, false);
            preview = stroke.AddComponent<LineRenderer>();
            preview.positionCount = 0;
            preview.widthMultiplier = 0.09f;
            ink = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ink.color = new Color(0.1f, 0.85f, 0.78f);
            preview.sharedMaterial = ink;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                Cancel();
                bridge.transform.localPosition = Vector3.zero;
                bridge.ResetPath();
                return;
            }
            if (Input.GetMouseButtonDown(0) && view.pixelRect.Contains(Input.mousePosition))
            {
                drawing = true;
                bridge.GetComponent<MeshRenderer>().enabled = false;
            }
            if (!drawing) return;
            var ray = view.ScreenPointToRay(Input.mousePosition);
            if (view.pixelRect.Contains(Input.mousePosition) && ground.Raycast(ray, out float distance))
            {
                var point = ray.GetPoint(distance);
                if (points.Count == 0 || (points[points.Count - 1] - point).sqrMagnitude >= 0.01f)
                {
                    points.Add(point);
                    preview.positionCount = points.Count;
                    preview.SetPosition(points.Count - 1, point);
                }
            }
            if (!Input.GetMouseButton(0))
            {
                ReplaceStroke(points);
                Cancel();
            }
        }

        public bool ReplaceStroke(IReadOnlyList<Vector3> stroke)
        {
            if (!factory.TryCreate(DrawKind.Bridge, stroke, out var entity)) return false;
            var next = entity.Root.GetComponent<ProceduralBridge>();
            next.transform.SetParent(transform, true);
            next.name = "BridgeMesh";
            var timber = next.GetComponent<BridgeTimber>();
            var previous = bridge.GetComponent<BridgeTimber>();
            timber.allowToggle = true;
            timber.textured = previous.textured;
            timber.plankWidth = previous.plankWidth;
            timber.Apply();
            bridge.CopySettingsTo(next);
            bridge.gameObject.SetActive(false);
            Destroy(bridge.gameObject);
            bridge = next;
            return true;
        }

        private void Cancel()
        {
            if (!drawing) return;
            drawing = false;
            points.Clear();
            preview.positionCount = 0;
            bridge.GetComponent<MeshRenderer>().enabled = true;
        }

        private void OnDisable() => Cancel();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
        }

        private void OnDestroy()
        {
            if (ink) Destroy(ink);
        }
    }
}
