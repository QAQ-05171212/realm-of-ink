using UnityEngine;

namespace RealmOfInk.Spatial
{
    public sealed class CourtyardRiver : MonoBehaviour
    {
        private Material water;
        private Texture2D wash;
        private Material gold;
        private Material foam;
        private readonly LineRenderer[] ripples = new LineRenderer[24];

        private Material Paint(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.color = color;
            return material;
        }

        public GameObject Create(Vector3 start, Vector3 end)
        {
            // Split the scene instance only. The model viewer keeps its uninterrupted road.
            var road = GameObject.Find("Courtyard/MainRoad").transform;
            var farRoad = Instantiate(road, road.parent);
            farRoad.name = "Far road";
            float halfLength = road.localScale.z * 0.5f;
            SetRoad(road, -halfLength, CourtyardBridge.NearBank);
            SetRoad(farRoad, CourtyardBridge.FarBank, halfLength);
            water = Paint(Color.white);
            // Stretch the noise along the current. The cube top maps the full river width.
            wash = new Texture2D(512, 64, TextureFormat.RGBA32, true)
                { name = "碧水", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[512 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 512; x++)
            {
                float wave = Mathf.PerlinNoise(x * .045f, y * .29f);
                float bank = Mathf.Abs(y / 31.5f - 1f);
                pixels[y * 512 + x] = Color.Lerp(new Color(.055f,.29f,.33f),
                    new Color(.35f,.69f,.61f), wave * .58f + bank * bank * .47f);
            }
            wash.SetPixels32(pixels);
            wash.Apply(true, true);
            water.mainTexture = wash;
            gold = Paint(new Color(1, 0.73f, 0.14f));
            foam = Paint(new Color(0.49f, 0.83f, 0.79f));
            var river = GameObject.CreatePrimitive(PrimitiveType.Cube);
            river.name = "River";
            river.transform.SetParent(transform, false);
            river.GetComponent<Collider>().enabled = false;
            float depth = CourtyardBridge.FarBank - CourtyardBridge.NearBank;
            float center = (start.z + end.z) / 2;
            river.transform.localPosition = new Vector3(0, 0.034f, center);
            river.transform.localScale = new Vector3(20, 0.068f, depth);
            river.GetComponent<Renderer>().sharedMaterial = water;
            var random = new System.Random(25);
            for (int i = 0; i < ripples.Length; i++)
            {
                var line = Stroke(transform, foam, 0.012f + i % 3 * .004f, 7);
                float x = (float)random.NextDouble() * 8 - 4;
                float z = center + ((float)random.NextDouble() - 0.5f) * (depth - 0.2f);
                for (int j = 0; j <= 6; j++)
                    line.SetPosition(j, new Vector3(x + j * (.031f + i % 5 * .019f),
                        .079f, z + .031f * Mathf.Sin(j + i)));
                ripples[i] = line;
            }
            var pads = new GameObject("Bridge landings");
            pads.transform.SetParent(transform, false);
            foreach (var pad in new[] { start, end })
            {
                var ring = Stroke(pads.transform, gold, 0.075f, 48);
                ring.loop = true;
                for (int i = 0; i < 48; i++)
                {
                    float angle = i * Mathf.PI / 24;
                    ring.SetPosition(i, pad + new Vector3(Mathf.Cos(angle)*0.34f, 0.035f, Mathf.Sin(angle)*0.34f));
                }
            }
            return pads;
        }

        private static void SetRoad(Transform road, float start, float end)
        {
            road.localPosition = new Vector3(0, 0.025f, (start + end) / 2);
            road.localScale = new Vector3(2.8f, 0.05f, end - start);
        }

        private static LineRenderer Stroke(Transform parent, Material mat, float width, int count)
        {
            var obj = new GameObject(count == 7 ? "Ripple" : "Landing");
            obj.transform.SetParent(parent, false);
            var line = obj.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = mat;
            line.widthMultiplier = width;
            line.positionCount = count;
            return line;
        }

        private void Update()
        {
            for (int i = 0; i < ripples.Length; i++)
                ripples[i].transform.localPosition = Vector3.right * (0.22f * Mathf.Sin(Time.time + i));
        }

        private void OnDestroy()
        {
            Destroy(wash);
            Destroy(water);
            Destroy(gold);
            Destroy(foam);
        }
    }
}
