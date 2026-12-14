using RealmOfInk.Shared;
using UnityEngine;

namespace RealmOfInk.Geometry
{
    public sealed class GeometryLabDemo : MonoBehaviour, ICurveSampler
    {
        public Vector3 p0 = new Vector3(-4, 0, 0);
        public Vector3 p1 = new Vector3(-2, 4, 0);
        public Vector3 p2 = new Vector3(2, 4, 0);
        public Vector3 p3 = new Vector3(4, 0, 0);
        public bool translate = true;
        public bool rotate = true;
        public bool scale = true;

        private const int Segments = 64;
        private LineRenderer curve;
        private LineRenderer line;
        private Material ink;
        private Vector3 origin;
        private Quaternion initialRotation;
        private Vector3 initialScale;
        private float elapsed;

        public Vector3 Position(float t)
        {
            float u = 1f - t;
            return u*u*u*p0 + 3f*u*u*t*p1 + 3f*u*t*t*p2 + t*t*t*p3;
        }

        public Vector3 Tangent(float t)
        {
            float u = 1f - t;
            return (u*u*(p1-p0) + 2f*u*t*(p2-p1) + t*t*(p3-p2)).normalized;
        }

        private LineRenderer CreateLine(string label, int count)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            // Keep world-space points fixed while visibility follows the cube.
            line.transform.SetParent(transform, false);
            line.useWorldSpace = true;
            line.sharedMaterial = ink;
            line.widthMultiplier = 0.08f;
            line.positionCount = count;
            return line;
        }

        private void Start()
        {
            origin = transform.position;
            initialRotation = transform.rotation;
            initialScale = transform.localScale;
            ink = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ink.color = new Color(0.1f, 0.85f, 0.78f);
            line = CreateLine("Line", 2);
            line.SetPosition(0, new Vector3(-4, -3, 0));
            line.SetPosition(1, new Vector3(4, -3, 0));
            curve = CreateLine("Bezier", Segments + 1);
        }

        private void Update()
        {
            for (int i = 0; i <= Segments; i++)
                curve.SetPosition(i, Position((float)i / Segments));

            elapsed += Time.deltaTime;
            float wave = Mathf.Sin(elapsed * 1.5f);
            transform.position = origin + Vector3.right * (translate ? 2f * wave : 0f);
            transform.rotation = initialRotation * Quaternion.Euler(0f, rotate ? elapsed * 60f : 0f, 0f);
            transform.localScale = initialScale * (scale ? 1f + 0.3f * wave : 1f);
        }

        private void OnDestroy()
        {
            if (line) Destroy(line.gameObject);
            if (curve) Destroy(curve.gameObject);
            if (ink) Destroy(ink);
        }
    }
}
