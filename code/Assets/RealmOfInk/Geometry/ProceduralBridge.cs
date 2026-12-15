using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Geometry
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class ProceduralBridge : MonoBehaviour
    {
        [Range(2, 16)] public float length = 10;
        [Range(0.5f, 6)] public float width = 2.6f;
        [Range(0.1f, 2)] public float thickness = 0.5f;
        [Range(0, 4)] public float height = 1.8f;
        [Range(2, 128)] public int resolution = 32;

        private Vector3[] path;
        private Mesh mesh;

        public bool SetStroke(IReadOnlyList<Vector3> worldPoints)
        {
            var points = new List<Vector3>();
            foreach (var point in worldPoints)
            {
                var local = transform.InverseTransformPoint(point);
                if (points.Count == 0 || Vector3.ProjectOnPlane(local - points[points.Count - 1], Vector3.up).sqrMagnitude >= 0.01f)
                    points.Add(local);
            }
            if (points.Count < 2) return false;
            float lengthSum = 0;
            for (int i = 1; i < points.Count; i++)
                lengthSum += Vector3.Distance(points[i - 1], points[i]);
            if (lengthSum < 0.75f) return false;

            // Filter jitter at uniform distances, keeping both landings fixed.
            path = Resample(points, Mathf.Clamp(Mathf.CeilToInt(lengthSum * 2), 4, 128));
            for (int pass = 0; pass < 4; pass++)
            {
                var source = (Vector3[])path.Clone();
                for (int i = 1; i < path.Length - 1; i++)
                    path[i] = (source[i - 1] + 2 * source[i] + source[i + 1]) / 4;
            }
            Rebuild();
            return true;
        }

        internal void CopySettingsTo(ProceduralBridge target)
        {
            target.length = length;
            target.width = width;
            target.height = height;
            target.thickness = thickness;
            target.resolution = resolution;
            target.Rebuild();
        }

        public void ResetPath()
        {
            path = null;
            Rebuild();
        }

        private static Vector3[] Resample(IReadOnlyList<Vector3> points, int segments)
        {
            var lengths = new float[points.Count];
            for (int i = 1; i < points.Count; i++)
                lengths[i] = lengths[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            var result = new Vector3[segments + 1];
            int end = 1;
            for (int i = 0; i <= segments; i++)
            {
                float target = lengths[lengths.Length - 1] * i / segments;
                while (end < lengths.Length - 1 && lengths[end] < target) end++;
                float fraction = Mathf.InverseLerp(lengths[end - 1], lengths[end], target);
                result[i] = Vector3.Lerp(points[end - 1], points[end], fraction);
            }
            return result;
        }

        private bool dirty = true;

        private void OnValidate() => dirty = true;

        private void OnEnable()
        {
            if (dirty) Rebuild();
        }

        private void Update()
        {
            if (dirty) Rebuild();
        }

        private void Rebuild()
        {
            dirty = false;
            if (!mesh) mesh = new Mesh { name = "Arch Bridge" };
            var collider = GetComponent<MeshCollider>();
            collider.sharedMesh = null;
            mesh.Clear();

            var centers = path == null
                ? Resample(new[] { Vector3.left * length / 2, Vector3.right * length / 2 }, resolution)
                : Resample(path, resolution);
            var sides = new Vector3[centers.Length];
            for (int i = 0; i <= resolution; i++)
            {
                var tangent = centers[Mathf.Min(i + 1, resolution)] - centers[Mathf.Max(i - 1, 0)];
                sides[i] = Vector3.Cross(tangent, Vector3.up).normalized;
                if (sides[i] == Vector3.zero) sides[i] = i > 0 ? sides[i - 1] : Vector3.forward;
            }

            // Limit the offset on tight bends so the inner edge cannot fold backwards.
            float halfWidth = width / 2;
            for (int i = 1; i <= resolution; i++)
            {
                float turn = (sides[i] - sides[i - 1]).magnitude;
                if (turn > 0.0001f)
                    halfWidth = Mathf.Min(halfWidth, 0.85f * Vector3.Distance(centers[i], centers[i - 1]) / turn);
            }

            // Four independent strips keep sharp edges across the width and smooth the arch.
            int capStart = (resolution + 1) * 8;
            var vertices = new Vector3[capStart + 8];
            var uv = new Vector2[vertices.Length];
            var indices = new int[resolution * 24 + 12];
            int cursor = 0;
            float distance = 0;
            Vector3 previous = default;

            void Quad(int a, int b, int c, int d)
            {
                indices[cursor++] = a;
                indices[cursor++] = b;
                indices[cursor++] = c;
                indices[cursor++] = c;
                indices[cursor++] = b;
                indices[cursor++] = d;
            }

            for (int i = 0; i <= resolution; i++)
            {
                float t = (float)i / resolution;
                var center = centers[i] + Vector3.up * (4 * height * t * (1 - t));
                if (i > 0) distance += Vector3.Distance(previous, center);
                previous = center;
                var near = center - sides[i] * halfWidth;
                var far = center + sides[i] * halfWidth;
                var drop = Vector3.down * thickness;
                int start = i * 8;
                vertices[start] = vertices[start + 7] = near;
                vertices[start + 1] = vertices[start + 2] = far;
                vertices[start + 3] = vertices[start + 4] = far + drop;
                vertices[start + 5] = vertices[start + 6] = near + drop;
                for (int face = 0; face < 4; face++)
                {
                    int a = start + face * 2;
                    uv[a] = new Vector2(distance, 0);
                    uv[a + 1] = new Vector2(distance, face % 2 == 0 ? 2 * halfWidth : thickness);
                    if (i > 0) Quad(a - 8, a - 7, a, a + 1);
                }
                if (i != 0 && i != resolution) continue;
                int cap = i == 0 ? capStart : capStart + 4;
                vertices[cap] = near;
                vertices[cap + 1] = far;
                vertices[cap + 2] = near + drop;
                vertices[cap + 3] = far + drop;
                uv[cap] = new Vector2(thickness, 0);
                uv[cap + 1] = new Vector2(thickness, 2 * halfWidth);
                uv[cap + 2] = Vector2.zero;
                uv[cap + 3] = new Vector2(0, 2 * halfWidth);
                if (i == 0) Quad(cap, cap + 2, cap + 1, cap + 3);
                else Quad(cap, cap + 1, cap + 2, cap + 3);
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            collider.sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}
