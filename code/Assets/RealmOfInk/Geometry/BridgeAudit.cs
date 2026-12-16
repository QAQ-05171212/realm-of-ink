#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RealmOfInk.Geometry
{
    public sealed partial class GeometryExperiments
    {
        private readonly List<Audit> audits = new();
        private int shape, view, face;
        private float pitch = 30, yaw = 20;
        private static readonly string[] Faces = { "桥面", "正侧面", "桥底", "负侧面", "起点端面", "终点端面" };

        private class Audit
        {
            public readonly string name;
            public readonly Vector3[] v, normals;
            public readonly Vector2[] uv;
            public readonly int[] indices;
            public readonly int segments;
            public int badIndex, flat, badNormal, winding, inward, flatUV;
            public bool Passed => badIndex + flat + badNormal + winding + inward + flatUV == 0;
            public Audit(string label, Mesh mesh)
            {
                name = label;
                v = mesh.vertices;
                normals = mesh.normals;
                uv = mesh.uv;
                indices = mesh.triangles;
                segments = (v.Length - 16) / 8;
                Check();
            }

            public int Face(int vertex) => vertex < v.Length - 8 ? vertex % 8 / 2 :
                vertex < v.Length - 4 ? 4 : 5;

            private Vector3 Center(int section)
            {
                int k = section * 8;
                return (v[k] + v[k + 3]) * .5f;
            }

            // Compare against an outward vector independent of triangle winding.
            private Vector3 Outward(int i)
            {
                int k = i / 8 * 8;
                switch (Face(i))
                {
                    case 0: return Vector3.up;
                    case 2: return Vector3.down;
                    case 1: return v[k+1] - v[k];
                    case 3: return v[k] - v[k+1];
                    case 4: return Center(0) - Center(1);
                    default: return Center(segments) - Center(segments-1);
                }
            }

            public void Check()
            {
                badIndex = flat = badNormal = winding = inward = flatUV = 0;
                for (int i = 0; i < v.Length; i++)
                {
                    if (i >= normals.Length || !(Mathf.Abs(normals[i].magnitude - 1) <= 1e-4f))
                        badNormal++;
                    if (i >= normals.Length || !(Vector3.Dot(normals[i], Outward(i)) > 0)) inward++;
                }
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i+1], c = indices[i+2];
                    if ((uint)a >= v.Length || (uint)b >= v.Length || (uint)c >= v.Length)
                    {
                        badIndex++;
                        continue;
                    }
                    var cross = Vector3.Cross(v[b]-v[a], v[c]-v[a]);
                    if (!(cross.magnitude > 1e-7f)) flat++;
                    else if (normals.Length != v.Length || !(Vector3.Dot(cross, normals[a]) > 0 &&
                        Vector3.Dot(cross, normals[b]) > 0 && Vector3.Dot(cross, normals[c]) > 0)) winding++;
                    if (uv.Length != v.Length || !(Mathf.Abs(Det(uv[b]-uv[a], uv[c]-uv[a])) > 1e-7f))
                        flatUV++;
                }
            }
        }

        private static float Det(Vector2 a, Vector2 b) => a.x*b.y - a.y*b.x;

        private string AuditCsv()
        {
            var result = new StringBuilder("path,segments,vertices,triangles,bad_index_faces,degenerate_faces,invalid_normals,winding_conflicts,inward_normals,invalid_uv_faces,status\n");
            foreach (var r in audits)
                result.AppendLine(string.Join(",", r.name, r.segments, r.v.Length, r.indices.Length/3,
                    r.badIndex, r.flat, r.badNormal, r.winding, r.inward, r.flatUV, r.Passed ? "PASS" : "FAIL"));
            return result.ToString();
        }

        private void VerifyAudits()
        {
            Debug.Log(AuditCsv());
            if (audits.Count != 12) throw new InvalidOperationException("Missing audits");
            for (int i = 0; i < audits.Count; i++)
            {
                var r = audits[i];
                int n = 4 << (i % 6);
                if (!r.Passed || r.segments != n || r.indices.Length != 24*n+12)
                    throw new InvalidOperationException("Bridge check failed: " + r.name + n);
            }
            for (int i = 0; i < 11; i++)
            {
                var frame = Render(audits[9], Mathf.Min(i,5), Mathf.Max(0,i-5), 20, 30);
                if (!Array.Exists(frame, pixel => pixel.r != 22))
                    throw new InvalidOperationException("Empty preview " + i);
            }
            // Mutate only a detached snapshot after recording the clean results.
            var test = audits[3];
            var t = test.indices;
            t[0] = -1;
            t[3] = t[4];
            (t[6], t[7]) = (t[7], t[6]);
            test.normals[40] *= -2;
            test.uv[t[12]] = test.uv[t[13]];
            test.Check();
            if (test.badIndex != 1 || test.flat == 0 || test.winding == 0 ||
                test.inward == 0 || test.badNormal == 0 || test.flatUV == 0)
                throw new InvalidOperationException("Missed injected defect");
        }

        private Texture2D preview;
        private (Audit, int, int, float, float) last;
        private const int W = 960, H = 360;

        private void OnDisable()
        {
            if (preview) DestroyImmediate(preview);
            if (uiFont) DestroyImmediate(uiFont);
        }

        private void DrawPreview(Rect area, Audit r)
        {
            var key = (r, view, face, yaw, pitch);
            if (!preview || last != key)
            {
                if (!preview) preview = new Texture2D(W, H, TextureFormat.RGBA32, false)
                    { hideFlags = HideFlags.HideAndDontSave };
                preview.SetPixels32(Render(r, view, face, yaw, pitch));
                preview.Apply();
                last = key;
            }
            GUI.DrawTexture(area, preview, ScaleMode.ScaleToFit);
        }

        // Orthographic CPU preview also runs in headless Unity without a camera or shader.
        private static Color32[] Render(Audit r, int mode, int part, float yaw, float pitch)
        {
            var pixels = new Color32[W*H];
            var depth = new float[pixels.Length];
            Array.Fill(pixels, new Color32(22, 32, 40, 255));
            Array.Fill(depth, float.PositiveInfinity);
            var rotation = Quaternion.Euler(pitch, 0, 0) * Quaternion.Euler(0, yaw, 0);
            var p = new Vector3[r.v.Length];
            var bounds = new Bounds();
            bool first = true;
            for (int i = 0; i < p.Length; i++)
            {
                if (mode == 5 && (part != r.Face(i) || i >= r.uv.Length)) continue;
                p[i] = mode == 5 ? (Vector3)r.uv[i] : rotation * r.v[i];
                if (first) bounds = new Bounds(p[i], Vector3.zero);
                bounds.Encapsulate(p[i]);
                first = false;
            }
            float scale = Mathf.Min((W-52)/bounds.size.x, (H-52)/bounds.size.y);
            for (int i = 0; i < p.Length; i++)
                p[i] = (p[i]-bounds.center)*scale + new Vector3(W/2, H/2);
            void Dot(Vector2 pos, int radius, Color32 color)
            {
                int x = Mathf.RoundToInt(pos.x), y = Mathf.RoundToInt(pos.y);
                for (int j = y-radius; j <= y+radius; j++)
                    for (int k = x-radius; k <= x+radius; k++)
                        if ((uint)k < W && (uint)j < H) pixels[j*W+k] = color;
            }
            void Line(Vector2 a, Vector2 b, Color32 color)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a,b)));
                for (int i = 0; i <= steps; i++) Dot(Vector2.Lerp(a,b,(float)i/steps),0,color);
            }
            var edge = new Color32(70, 231, 216, 255);
            for (int i = 0; i < r.indices.Length; i += 3)
            {
                int a = r.indices[i], b = r.indices[i+1], c = r.indices[i+2];
                if ((uint)a >= p.Length || (uint)b >= p.Length || (uint)c >= p.Length) continue;
                if (mode == 1 || mode == 5)
                {
                    if (mode == 5 && (part != r.Face(a) || r.uv.Length != p.Length)) continue;
                    Line(p[a],p[b],edge);
                    Line(p[b],p[c],edge);
                    Line(p[c],p[a],edge);
                    continue;
                }
                Vector2 origin = p[a], u = p[b]-p[a], v = p[c]-p[a];
                float area = Det(u,v);
                if (Mathf.Abs(area) < 1e-5f) continue;
                var min = Vector3.Min(p[a],Vector3.Min(p[b],p[c]));
                var max = Vector3.Max(p[a],Vector3.Max(p[b],p[c]));
                var normal = Vector3.Cross(p[b]-p[a],p[c]-p[a]).normalized;
                float light = .45f + .55f*Mathf.Max(0,Vector3.Dot(normal,new Vector3(-.3f,.6f,-.74f)));
                Color32 solid = new Color(.24f*light,.78f*light,.73f*light);
                for (int y = Mathf.CeilToInt(min.y); y <= max.y; y++)
                for (int x = Mathf.CeilToInt(min.x); x <= max.x; x++)
                {
                    var delta = new Vector2(x,y)-origin;
                    float f = Det(delta,v)/area, g = Det(u,delta)/area, h = 1-f-g;
                    if (f < 0 || g < 0 || h < 0) continue;
                    int k = y*W+x;
                    float z = h*p[a].z + f*p[b].z + g*p[c].z;
                    if (z >= depth[k]) continue;
                    depth[k] = z;
                    pixels[k] = solid;
                    if (mode != 4 || r.uv.Length != p.Length) continue;
                    var uv = (h*r.uv[a]+f*r.uv[b]+g*r.uv[c])*4;
                    float value = ((Mathf.FloorToInt(uv.x)+Mathf.FloorToInt(uv.y)) & 1) == 0 ? light : .19f*light;
                    pixels[k] = new Color(value,value,value);
                }
            }
            for (int i = 0; i < p.Length; i++)
            {
                if (mode == 2) Dot(p[i],3,Color.yellow);
                if (mode == 3 && i < r.normals.Length)
                    Line(p[i],p[i]+rotation*r.normals[i].normalized*22,new Color32(255,128,60,255));
            }
            return pixels;
        }
    }
}
#endif
