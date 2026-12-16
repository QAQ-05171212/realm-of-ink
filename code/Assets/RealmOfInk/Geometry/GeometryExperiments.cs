#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RealmOfInk.Geometry
{
    public sealed partial class GeometryExperiments : EditorWindow
    {
        private class Sample
        {
            public Vector3[] points;
            public int vertices, triangles;
            public float maxError;
            public int Segments => points.Length - 1;
        }

        private readonly List<Sample> curves = new(), bridges = new();
        private int selected = 3, mode;
        private const int Checks = 4096;

        [MenuItem("Realm of Ink/Geometry/Sampling Lab")]
        private static void Open()
        {
            var window = GetWindow<GeometryExperiments>("几何实验室");
            window.minSize = new Vector2(560, 620);
        }

        private static Sample Measure(Vector3[] points, Func<float, Vector3> exact)
        {
            var row = new Sample { points = points };
            for (int i = 0; i <= Checks; i++)
            {
                float t = (float)i / Checks;
                float index = t * row.Segments;
                int k = Mathf.Min((int)index, row.Segments - 1);
                var estimate = Vector3.Lerp(points[k], points[k + 1], index - k);
                row.maxError = Mathf.Max(row.maxError, Vector3.Distance(exact(t), estimate));
            }
            return row;
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("几何实验室");
            curves.Clear();
            bridges.Clear();
            audits.Clear();
            // Keep all callbacks disabled. ResetPath explicitly builds the temporary mesh.
            var root = new GameObject("Sampling probe") { hideFlags = HideFlags.HideAndDontSave };
            root.SetActive(false);
            try
            {
                var curve = root.AddComponent<GeometryLabDemo>();
                var bridge = root.AddComponent<ProceduralBridge>();
                for (int n = 4; n <= 128; n *= 2)
                {
                    var samples = new Vector3[n + 1];
                    for (int i = 0; i <= n; i++) samples[i] = curve.Position((float)i / n);
                    curves.Add(Measure(samples, curve.Position));

                    bridge.resolution = n;
                    bridge.ResetPath();
                    var mesh = root.GetComponent<MeshFilter>().sharedMesh;
                    var v = mesh.vertices;
                    var deck = new Vector3[n + 1];
                    // First pair of each eight-vertex cross section spans the top face.
                    for (int i = 0; i <= n; i++) deck[i] = (v[8*i] + v[8*i+1]) * 0.5f;
                    var row = Measure(deck, t => new Vector3(bridge.length * (t - 0.5f),
                        4 * bridge.height * t * (1 - t), 0));
                    row.vertices = mesh.vertexCount;
                    row.triangles = mesh.triangles.Length / 3;
                    bridges.Add(row);
                    audits.Add(new Audit("Straight", mesh));
                }
                var stroke = new Vector3[41];
                for (int i = 0; i < stroke.Length; i++)
                    stroke[i] = new Vector3(i * .25f - 5, 0, Mathf.Sin(i * Mathf.PI / 20));
                for (int n = 4; n <= 128; n *= 2)
                {
                    bridge.resolution = n;
                    if (!bridge.SetStroke(stroke)) throw new InvalidOperationException("Invalid S stroke");
                    audits.Add(new Audit("S", root.GetComponent<MeshFilter>().sharedMesh));
                }
            }
            finally
            {
                var mesh = root.GetComponent<MeshFilter>()?.sharedMesh;
                DestroyImmediate(root);
                if (mesh) DestroyImmediate(mesh);
            }
        }

        private string Report()
        {
            var csv = new StringBuilder("experiment,segments,points,vertices,triangles,max_error\n");
            foreach (var rows in new[] { curves, bridges })
                foreach (var r in rows)
                    csv.AppendFormat(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5:F8}\n",
                        rows == curves ? "Bezier" : "Bridge", r.Segments, r.points.Length,
                        r.vertices, r.triangles, r.maxError);
            return csv.ToString();
        }

        public static void Verify()
        {
            var lab = CreateInstance<GeometryExperiments>();
            try
            {
                Debug.Log(lab.Report());
                lab.VerifyAudits();
                foreach (var rows in new[] { lab.curves, lab.bridges })
                {
                    if (rows.Count != 6) throw new InvalidOperationException("Missing samples");
                    float previous = float.PositiveInfinity;
                    for (int i = 0; i < rows.Count; i++)
                    {
                        var r = rows[i];
                        int n = 4 << i;
                        if (r.Segments != n || !(r.maxError > 0 && r.maxError < previous) ||
                            (rows == lab.bridges && (r.vertices != 8*n+16 || r.triangles != 8*n+4 ||
                            Mathf.Abs(r.maxError - 1.8f/(n*n)) > 0.000002f)))
                            throw new InvalidOperationException("Unexpected measurement at " + n);
                        previous = r.maxError;
                    }
                }
            }
            finally { DestroyImmediate(lab); }
        }
    }
}
#endif
