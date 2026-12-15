using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Geometry
{
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
    public sealed class DrawnEffect : MonoBehaviour
    {
        private Mesh mesh;
        private Material ink;

        private void Display(Vector3[] vertices, int[] triangles, Color color)
        {
            mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            ink = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ink.color = color;
            GetComponent<MeshRenderer>().sharedMaterial = ink;
        }

        // CombatLab rotates the projectile using its local +Z axis.
        public void BuildSword()
        {
            var vertices = new[] {
                new Vector3(0,0,1.05f), new Vector3(0,0,-0.4f),
                new Vector3(0.14f,0,-0.18f), new Vector3(0,0.07f,-0.18f),
                new Vector3(-0.14f,0,-0.18f), new Vector3(0,-0.07f,-0.18f)
            };
            Display(vertices, new[] { 0,2,3, 0,3,4, 0,4,5, 0,5,2, 1,3,2, 1,4,3, 1,5,4, 1,2,5 },
                new Color(0.16f,0.95f,0.84f));
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
            box.isTrigger = true;
        }

        public void BuildShield()
        {
            // Open rings leave the player visible inside the ward.
            const int segments = 48;
            const float radius = 1.24f;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            for (int ring = 0; ring < 4; ring++)
            {
                var rotation = ring == 0 ? Quaternion.identity : Quaternion.Euler(90, ring * 60, 0);
                int start = vertices.Count;
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * 2 * Mathf.PI / segments;
                    var radial = rotation * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    vertices.Add(radial * (radius - 0.035f));
                    vertices.Add(radial * radius);
                    int a = start + 2 * i;
                    int b = start + 2 * ((i + 1) % segments);
                    indices.AddRange(new[] { a,a+1,b, b,a+1,b+1, b,a+1,a, b+1,a+1,b });
                }
            }
            Display(vertices.ToArray(), indices.ToArray(), new Color(1,0.75f,0.26f));
            var sphere = gameObject.AddComponent<SphereCollider>();
            sphere.radius = radius;
            sphere.isTrigger = true;
        }

        private void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (ink) Destroy(ink);
        }
    }
}
