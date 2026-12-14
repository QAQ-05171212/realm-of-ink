using System.Diagnostics;
using RealmOfInk.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmOfInk.Shadow
{
    [DisallowMultipleComponent]
    public sealed class CustomShadowMap : MonoBehaviour, IShadowProvider
    {
        [SerializeField] private Light source;
        [SerializeField] private Transform focus;
        [SerializeField] private Renderer[] casters = new Renderer[0];
        [SerializeField] private Shader depthShader;
        [SerializeField, Range(256, 4096)] private int resolution = 1024;
        [SerializeField, Min(.1f)] private float halfExtent = 8;
        [SerializeField, Min(.01f)] private float near = .1f;
        [SerializeField, Min(1)] private float far = 32;
        [SerializeField, Range(0, .02f)] private float bias = .001f;
        [SerializeField, Range(0, .01f)] private float slopeBias = .0015f;
        [SerializeField, Range(0, 2)] private int filterRadius = 1;
        private static CustomShadowMap owner;
        private RenderTexture depth;
        private Material depthMaterial;
        private CommandBuffer commands;
        private ShadowFrame frame;
        private bool valid;
        private int lastFrame = -1;
        public int DrawCount { get; private set; }
        public double CpuSubmissionMilliseconds { get; private set; }
        public int Resolution { get { return resolution; } set { resolution = Mathf.ClosestPowerOfTwo(Mathf.Clamp(value, 256, 4096)); } }
        public float Bias { get { return bias; } set { bias = Mathf.Clamp(value, 0, .02f); } }
        public float SlopeBias { get { return slopeBias; } set { slopeBias = Mathf.Clamp(value, 0, .01f); } }
        public int FilterRadius { get { return filterRadius; } set { filterRadius = Mathf.Clamp(value, 0, 2); } }
        public Light Source => source;

        public void Configure(Light light, Transform centre, Renderer[] objects, Shader casterShader)
        {
            source = light; focus = centre; casters = objects; depthShader = casterShader;
            valid = false; lastFrame = -1;
        }

        public bool TryGetFrame(out ShadowFrame result) { result = frame; return isActiveAndEnabled && valid; }

        private void OnEnable()
        {
            if (owner != null && owner != this)
            {
                UnityEngine.Debug.LogError("Only one custom directional shadow provider may publish globals at a time.", this);
                enabled = false; return;
            }
            owner = this;
            commands = new CommandBuffer { name = "ROI custom shadow depth" };
            RenderPipelineManager.beginCameraRendering += RenderDepth;
        }

        private bool EnsureResources()
        {
            if (depthMaterial == null)
            {
                if (depthShader == null) depthShader = Shader.Find("Hidden/RealmOfInk/ShadowDepth");
                if (depthShader == null || !depthShader.isSupported) return false;
                depthMaterial = new Material(depthShader) { hideFlags = HideFlags.HideAndDontSave };
            }
            int size = Mathf.ClosestPowerOfTwo(Mathf.Clamp(resolution, 256, Mathf.Min(4096, SystemInfo.maxTextureSize)));
            if (depth != null && depth.width == size && depth.IsCreated()) return true;
            valid = false;
            if (depth != null) { depth.Release(); DestroyObject(depth); }
            // Point samples of the independently rendered red channel, never an engine shadow map.
            if (!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat)) return false;
            depth = new RenderTexture(size, size, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear)
            {
                name = "ROI independent light depth", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, useMipMap = false, antiAliasing = 1,
                hideFlags = HideFlags.HideAndDontSave
            };
            return depth.Create();
        }

        private void RenderDepth(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection) return;
            if (Application.isPlaying && lastFrame == Time.frameCount) return;
            valid = false;
            if (source == null || !source.isActiveAndEnabled || source.type != LightType.Directional || !EnsureResources())
            {
                Shader.SetGlobalFloat("_ROI_ShadowValid", 0); return;
            }
            Stopwatch watch = Stopwatch.StartNew();
            Quaternion rotation = source.transform.rotation;
            Vector3 centre = focus != null ? focus.position : Vector3.zero;
            Vector3 position = centre - source.transform.forward * (far * .5f);
            Matrix4x4 view = ShadowMath.View(position, rotation);
            Matrix4x4 projection = ShadowMath.Projection(halfExtent, near, far);
            Matrix4x4 textureMatrix = ShadowMath.TextureMatrix(view, projection);
            commands.Clear();
            commands.BeginSample("ROI custom shadow depth");
            commands.SetRenderTarget(depth);
            commands.SetViewport(new Rect(0, 0, depth.width, depth.height));
            commands.ClearRenderTarget(true, true, Color.white);
            // Native RT Y orientation and reversed hardware Z affect rasterisation only.
            commands.SetGlobalMatrix("_ROI_ShadowRasterVP", GL.GetGPUProjectionMatrix(projection, true) * view);
            commands.SetGlobalMatrix("_ROI_WorldToShadowTexture", textureMatrix);
            DrawCount = 0;
            foreach (Renderer caster in casters)
            {
                if (caster == null || !caster.enabled || !caster.gameObject.activeInHierarchy) continue;
                if (!(caster is MeshRenderer) && !(caster is SkinnedMeshRenderer)) continue;
                Mesh mesh = caster is SkinnedMeshRenderer skin ? skin.sharedMesh : caster.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null) continue;
                for (int sub = 0; sub < mesh.subMeshCount; ++sub)
                { commands.DrawRenderer(caster, depthMaterial, sub, 0); ++DrawCount; }
            }
            commands.SetGlobalTexture("_ROI_ShadowDepth", depth);
            commands.SetGlobalVector("_ROI_ShadowTexelSize", new Vector4(1f / depth.width, 1f / depth.height, depth.width, depth.height));
            commands.SetGlobalVector("_ROI_ShadowSettings", new Vector4(bias, slopeBias, filterRadius, 0));
            Vector3 lightDirection = -source.transform.forward;
            commands.SetGlobalVector("_ROI_ShadowLightDirection", new Vector4(lightDirection.x, lightDirection.y, lightDirection.z, 0));
            Color lightColour = source.color.linear * source.intensity;
            commands.SetGlobalColor("_ROI_ShadowLightColor", lightColour);
            commands.SetGlobalFloat("_ROI_ShadowValid", 1);
            commands.EndSample("ROI custom shadow depth");
            // The URP camera sets its own target/viewport next. Do not change its view matrices.
            commands.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
            commands.SetViewport(camera.pixelRect);
            context.ExecuteCommandBuffer(commands);
            frame = new ShadowFrame {
                DepthTexture = depth, WorldToShadowTexture = textureMatrix,
                DepthDirection = ShadowDepthDirection.NearZeroFarOne,
                TexelSize = new Vector2(1f / depth.width, 1f / depth.height), DepthBias = bias
            };
            valid = true; lastFrame = Time.frameCount;
            watch.Stop(); CpuSubmissionMilliseconds = watch.Elapsed.TotalMilliseconds;
        }

        private static void DestroyObject(Object item)
        {
            if (Application.isPlaying) Destroy(item); else DestroyImmediate(item);
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= RenderDepth;
            commands?.Release(); commands = null;
            if (depth != null) { depth.Release(); DestroyObject(depth); depth = null; }
            if (depthMaterial != null) { DestroyObject(depthMaterial); depthMaterial = null; }
            valid = false; lastFrame = -1;
            if (owner == this) { owner = null; Shader.SetGlobalFloat("_ROI_ShadowValid", 0); }
        }
    }
}
