using UnityEngine;

namespace RealmOfInk.Lighting
{
    // Owned by module 03 (Lighting). Drives the self-authored Phong material with
    // an adjustable directional light and ambient term. The light is a custom
    // shader uniform (NOT the engine Light component), per AGENTS.md.
    //
    // Light and ambient are written as global shader properties so every material
    // using the RealmOfInk/Phong shader shares one light; base/specular/shininess
    // stay per-material. Press T to toggle Phong (per-pixel) vs Gouraud (per-vertex)
    // shading; arrow keys orbit the light direction at runtime.
    public sealed class PhongLightController : MonoBehaviour
    {
        public enum ShadingMode { Phong, Gouraud }

        [Header("Light (global)")]
        public Vector3 lightDirection = new Vector3(0.5f, 0.9f, 0.3f);
        public Color lightColor = Color.white;
        public float lightIntensity = 1.2f;

        [Header("Ambient (global)")]
        public Color ambientColor = new Color(0.16f, 0.16f, 0.18f, 1f);

        [Header("Shading")]
        public ShadingMode shadingMode = ShadingMode.Phong;

        [Header("Live adjustment")]
        public bool allowKeyAdjust = true;

        private static readonly int LightDir = Shader.PropertyToID("_LightDir");
        private static readonly int LightColor = Shader.PropertyToID("_LightColor");
        private static readonly int AmbientColor = Shader.PropertyToID("_AmbientColor");

        private void Awake()
        {
            Apply();
        }

        private void Update()
        {
            if (allowKeyAdjust)
                ReadAdjustment();
            Apply();
        }

        private void ReadAdjustment()
        {
            float yaw = 0f, pitch = 0f;
            if (Input.GetKey(KeyCode.RightArrow)) yaw += 1f;
            if (Input.GetKey(KeyCode.LeftArrow)) yaw -= 1f;
            if (Input.GetKey(KeyCode.UpArrow)) pitch += 1f;
            if (Input.GetKey(KeyCode.DownArrow)) pitch -= 1f;
            if (yaw != 0f || pitch != 0f)
                lightDirection = Quaternion.Euler(pitch * 60f * Time.deltaTime, yaw * 60f * Time.deltaTime, 0f) * lightDirection;
            if (Input.GetKeyDown(KeyCode.T))
                shadingMode = shadingMode == ShadingMode.Phong ? ShadingMode.Gouraud : ShadingMode.Phong;
        }

        private void Apply()
        {
            Vector3 dir = lightDirection.sqrMagnitude > 1e-6f ? lightDirection.normalized : Vector3.up;
            Shader.SetGlobalVector(LightDir, new Vector4(dir.x, dir.y, dir.z, 0f));
            Shader.SetGlobalColor(LightColor, lightColor * lightIntensity);
            Shader.SetGlobalColor(AmbientColor, ambientColor);
            if (shadingMode == ShadingMode.Gouraud)
                Shader.EnableKeyword("_GOURAUD");
            else
                Shader.DisableKeyword("_GOURAUD");
        }
    }
}
