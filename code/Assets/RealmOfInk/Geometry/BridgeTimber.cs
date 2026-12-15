using UnityEngine;

namespace RealmOfInk.Geometry
{
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class BridgeTimber : MonoBehaviour
    {
        [Min(0.1f)] public float plankWidth = 0.4f;
        private const int Boards = 4;
        private Material wood;
        private Texture2D grain;
        public bool allowToggle;
        public bool textured = true;
        private float appliedWidth;

        private void Awake()
        {
            grain = MakeTile();
            wood = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Bridge Timber" };
            wood.SetFloat("_Smoothness", 0.22f);
            GetComponent<MeshRenderer>().sharedMaterial = wood;
            Apply();
        }

        private void Update()
        {
            bool toggle = allowToggle && Input.GetKeyDown(KeyCode.T);
            if (toggle) textured = !textured;
            if (toggle || appliedWidth != plankWidth) Apply();
        }

        internal void Apply()
        {
            appliedWidth = plankWidth;
            float tileSize = Boards * Mathf.Max(0.1f, plankWidth);
            wood.SetTexture("_BaseMap", textured ? grain : Texture2D.whiteTexture);
            wood.SetTextureScale("_BaseMap", Vector2.one / tileSize);
            wood.SetColor("_BaseColor", textured ? Color.white : new Color(0.63f, 0.38f, 0.21f));
        }

        private static Texture2D MakeTile()
        {
            const int size = 512;
            var tile = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Cedar planks", wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 8
            };
            var pixels = new Color32[size * size];
            var random = new System.Random(2026);
            float[] shades = { 1f, 0.85f, 1.08f, 0.93f };
            for (int y = 0; y < size; y++)
            {
                // Integer frequencies keep the grain continuous across the V seam.
                float angle = 2 * Mathf.PI * y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) * Boards / size;
                    int board = (int)u;
                    float across = u - board;
                    float edge = Mathf.Min(across, 1 - across);
                    float warp = 0.025f * Mathf.Sin(angle + 3 * u) + 0.012f * Mathf.Sin(2 * angle + 9 * u);
                    float rings = 80 * (u + warp) + 2 * Mathf.Sin(23 * u + angle);
                    float tone = shades[board] + 0.055f * Mathf.Sin(rings) + 0.035f * Mathf.Sin(3 * rings);
                    tone += 0.08f * ((float)random.NextDouble() - 0.5f);
                    tone *= Mathf.Lerp(0.22f, 1f, Mathf.SmoothStep(0, 1, edge / 0.04f));
                    pixels[y * size + x] = new Color(0.74f * tone, 0.49f * tone, 0.29f * tone);
                }
            }
            tile.SetPixels32(pixels);
            tile.Apply(true, true);
            return tile;
        }

        private void OnDestroy()
        {
            if (wood) Destroy(wood);
            if (grain) Destroy(grain);
        }
    }
}
