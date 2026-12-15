using UnityEngine;

namespace RealmOfInk.Spatial
{
    public sealed class CourtyardRiver : MonoBehaviour
    {
        private Material water;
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
            water = Paint(new Color(0.09f, 0.43f, 0.46f));
            gold = Paint(new Color(1, 0.73f, 0.14f));
            foam = Paint(new Color(0.49f, 0.83f, 0.79f));
            var river = GameObject.CreatePrimitive(PrimitiveType.Cube);
            river.name = "River";
            river.transform.SetParent(transform, false);
            river.GetComponent<Collider>().enabled = false;
            float depth = CourtyardBridge.FarBank - CourtyardBridge.NearBank;
            float center = (start.z + end.z) / 2;
            river.transform.position = new Vector3(0, 0.034f, center);
            river.transform.localScale = new Vector3(20, 0.068f, depth);
            river.GetComponent<Renderer>().sharedMaterial = water;
            var random = new System.Random(25);
            for (int i = 0; i < ripples.Length; i++)
            {
                var line = Stroke(transform, foam, 0.022f, 2);
                float x = (float)random.NextDouble() * 8 - 4;
                float z = center + ((float)random.NextDouble() - 0.5f) * (depth - 0.2f);
                line.SetPosition(0, new Vector3(x, 0.079f, z));
                line.SetPosition(1, new Vector3(x + 0.14f + i % 5 * 0.09f, 0.079f, z));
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
            var obj = new GameObject(count == 2 ? "Ripple" : "Landing");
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
            Destroy(water);
            Destroy(gold);
            Destroy(foam);
        }
    }
}
