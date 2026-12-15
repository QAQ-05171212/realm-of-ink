using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Geometry
{
    public sealed class BrushViewer : MonoBehaviour
    {
        private Transform pivot;
        private Camera lens;
        private GameObject edges, points, normals;
        private readonly List<Object> owned = new List<Object>();
        private bool inspecting;
        private string stats;
        private Vector3 lastMouse;
        private const float Fit = 0.41f;

        public void Initialize(Camera camera)
        {
            lens = camera;
            lens.orthographic = true;
            pivot = new GameObject("Brush pivot").transform;
            pivot.SetParent(transform, false);
            var source = Resources.Load<GameObject>("GeometryLab/brush-study");
            var model = Instantiate(source, pivot);
            var filter = model.GetComponentInChildren<MeshFilter>();
            var mesh = filter.sharedMesh;
            var renderer = filter.GetComponent<MeshRenderer>();
            model.transform.position -= renderer.bounds.center;
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                var original = slots[i];
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.name = original.name;
                material.color = original.color;
                bool bronze = original.name == "Bronze";
                material.SetFloat("_Metallic", bronze ? 0.55f : 0);
                material.SetFloat("_Smoothness", bronze ? 0.65f : 0.32f);
                slots[i] = material;
                owned.Add(material);
            }
            renderer.sharedMaterials = slots;
            var vertices = mesh.vertices;
            var directions = mesh.normals;
            var triangles = mesh.triangles;
            stats = $"Vertices {vertices.Length}    Triangles {triangles.Length / 3}    Submeshes {mesh.subMeshCount}    UV {mesh.uv.Length}";
            var wire = new List<Vector3>();
            var markers = new List<Vector3>();
            var rays = new List<Vector3>();
            var seen = new HashSet<(int, int)>();
            for (int i = 0; i < triangles.Length; i++)
            {
                int a = triangles[i];
                int b = triangles[i % 3 == 2 ? i - 2 : i + 1];
                if (!seen.Add((Mathf.Min(a, b), Mathf.Max(a, b)))) continue;
                wire.Add(vertices[a] + directions[a] * 0.00015f);
                wire.Add(vertices[b] + directions[b] * 0.00015f);
            }
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = vertices[i] + directions[i] * 0.00035f;
                rays.Add(p);
                rays.Add(p + directions[i] * 0.009f);
                foreach (var axis in axes)
                {
                    markers.Add(p - axis * 0.001f);
                    markers.Add(p + axis * 0.001f);
                }
            }
            edges = Overlay(filter.transform, "Edges", wire, new Color(0.22f, 0.92f, 0.88f));
            points = Overlay(filter.transform, "Vertices", markers, new Color(1, 0.78f, 0.2f));
            normals = Overlay(filter.transform, "Normals", rays, new Color(1, 0.42f, 0.32f));
            ResetView();
        }

        private GameObject Overlay(Transform parent, string label, List<Vector3> data, Color color)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(parent, false);
            var mesh = new Mesh { name = label };
            mesh.SetVertices(data);
            var indices = new int[data.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.color = color;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            owned.Add(mesh);
            owned.Add(mat);
            return obj;
        }

        public void Inspect(bool enabled)
        {
            ResetView();
            if (enabled)
            {
                // Frame the ferrule where the mesh rings and material seams are easiest to see.
                lens.orthographicSize = 0.086f;
                lens.transform.position = pivot.TransformPoint(Vector3.down * 0.185f) + Vector3.back * 2;
            }
            inspecting = enabled;
            edges.SetActive(enabled);
            points.SetActive(false);
            normals.SetActive(false);
        }

        private void ResetView()
        {
            pivot.localRotation = Quaternion.Euler(0, 0, -49);
            lens.transform.SetPositionAndRotation(new Vector3(0, 0, -2), Quaternion.identity);
            lens.orthographicSize = Fit;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R)) ResetView();
            if (inspecting)
            {
                if (Input.GetKeyDown(KeyCode.W)) edges.SetActive(!edges.activeSelf);
                if (Input.GetKeyDown(KeyCode.V)) points.SetActive(!points.activeSelf);
                if (Input.GetKeyDown(KeyCode.N)) normals.SetActive(!normals.activeSelf);
            }
            var mouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) lastMouse = mouse;
            var delta = mouse - lastMouse;
            lastMouse = mouse;
            if (!lens.pixelRect.Contains(mouse)) return;
            if (Input.GetMouseButton(0))
                pivot.Rotate(delta.y * 0.4f, -delta.x * 0.4f, 0, Space.World);
            if (Input.GetMouseButton(1))
                lens.transform.position -= delta * (2 * lens.orthographicSize / lens.pixelHeight);
            float zoom = Mathf.Pow(0.84f, Input.mouseScrollDelta.y);
            lens.orthographicSize = Mathf.Clamp(lens.orthographicSize * zoom, 0.025f, 0.9f);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12, 12, Mathf.Min(Screen.width - 24, 465), inspecting ? 112 : 58), GUI.skin.box);
            GUILayout.Label(inspecting ? "05   Brush mesh" : "04   Brush study");
            GUILayout.Label("Drag: rotate    Right drag: pan    Scroll: zoom    R: reset");
            if (inspecting)
            {
                GUILayout.Label(stats);
                GUILayout.BeginHorizontal();
                edges.SetActive(GUILayout.Toggle(edges.activeSelf, "W  Wireframe"));
                points.SetActive(GUILayout.Toggle(points.activeSelf, "V  Vertices"));
                normals.SetActive(GUILayout.Toggle(normals.activeSelf, "N  Normals"));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            foreach (var asset in owned) Destroy(asset);
        }
    }
}
