using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace RealmOfInk.NPR.Rendering
{
    public sealed class InkRenderPass : ScriptableRenderPass
    {
        private static readonly int InkTextureId = Shader.PropertyToID("_InkTexture");
        private InkRenderSettings settings;
        private Material inkMaterial, compositeMaterial;

        public InkRenderPass() { ConfigureInput(ScriptableRenderPassInput.Depth); }
        public void Setup(InkRenderSettings value) { settings = value; }

        private static void CopyMaterial(ref Material runtime, Material source)
        {
            if (runtime == null || runtime.shader != source.shader)
            {
                CoreUtils.Destroy(runtime);
                runtime = CoreUtils.CreateEngineMaterial(source.shader);
            }
            runtime.CopyPropertiesFromMaterial(source);
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            if (settings == null || settings.inkMaterial == null || settings.compositeMaterial == null ||
                settings.inkTransition <= 0) return;
            var resources = frameData.Get<UniversalResourceData>();
            var cameraData = frameData.Get<UniversalCameraData>();
            if (resources.isActiveTargetBackBuffer || !resources.activeColorTexture.IsValid() ||
                !resources.activeDepthTexture.IsValid() || !resources.cameraDepthTexture.IsValid()) return;

            CopyMaterial(ref inkMaterial, settings.inkMaterial);
            CopyMaterial(ref compositeMaterial, settings.compositeMaterial);
            inkMaterial.SetFloat("_InkTransition", Mathf.Clamp01(settings.inkTransition));
            inkMaterial.SetVector("_TransitionOrigin", settings.transitionOrigin);
            inkMaterial.SetFloat("_TransitionRadius", settings.transitionRadius);
            inkMaterial.SetFloat("_TransitionFeather", settings.transitionFeather);
            inkMaterial.SetFloat("_OverlayOnly", 1);
            inkMaterial.SetFloat("_ZWrite", 0);

            var renderers = new List<Renderer>();
            var planes = GeometryUtility.CalculateFrustumPlanes(cameraData.camera);
            int mask = settings.inkLayerMask.value & cameraData.camera.cullingMask;
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (renderer == null || !renderer.enabled || renderer.forceRenderingOff ||
                    !renderer.gameObject.activeInHierarchy || (mask & (1 << renderer.gameObject.layer)) == 0 ||
                    !GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) continue;
                Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh :
                    renderer is MeshRenderer ? renderer.GetComponent<MeshFilter>()?.sharedMesh : null;
                if (mesh != null) renderers.Add(renderer);
            }
            if (renderers.Count == 0) return;

            var desc = graph.GetTextureDesc(resources.activeColorTexture);
            desc.name = "_ROI_InkColor";
            // Camera HDR buffers may have no alpha; the overlay carries coverage.
            desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm;
            desc.clearBuffer = true;
            desc.clearColor = Color.clear;
            var inkTexture = graph.CreateTexture(desc);
            using (var builder = graph.AddRasterRenderPass<InkPassData>("ROI Ink NPR", out var inkData))
            {
                inkData.renderers = renderers.ToArray();
                inkData.material = inkMaterial;
                builder.SetRenderAttachment(inkTexture, 0);
                builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                builder.SetGlobalTextureAfterPass(inkTexture, InkTextureId);
                builder.SetRenderFunc((InkPassData pass, RasterGraphContext context) =>
                {
                    foreach (var renderer in pass.renderers)
                    {
                        if (renderer == null) continue;
                        Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh :
                            renderer.GetComponent<MeshFilter>()?.sharedMesh;
                        if (mesh == null) continue;
                        for (int i = 0; i < mesh.subMeshCount; ++i)
                            context.cmd.DrawRenderer(renderer, pass.material, i, 0);
                    }
                });
            }

            desc = graph.GetTextureDesc(resources.activeColorTexture);
            desc.name = "_ROI_Composite";
            desc.clearBuffer = false;
            var output = graph.CreateTexture(desc);
            using (var builder = graph.AddRasterRenderPass<CompositeData>("ROI Ink Composite", out var compositeData))
            {
                compositeData.source = resources.activeColorTexture;
                compositeData.material = compositeMaterial;
                builder.UseTexture(compositeData.source, AccessFlags.Read);
                builder.UseGlobalTexture(InkTextureId, AccessFlags.Read);
                builder.SetRenderAttachment(output, 0);
                builder.SetRenderFunc((CompositeData pass, RasterGraphContext context) =>
                    Blitter.BlitTexture(context.cmd, pass.source, new Vector4(1, 1, 0, 0), pass.material, 0));
            }
            graph.AddCopyPass(output, resources.activeColorTexture, passName: "ROI Composite To Camera");
        }

        public void Dispose()
        {
            CoreUtils.Destroy(inkMaterial);
            CoreUtils.Destroy(compositeMaterial);
            inkMaterial = compositeMaterial = null;
        }
        private sealed class InkPassData { public Renderer[] renderers; public Material material; }
        private sealed class CompositeData { public TextureHandle source; public Material material; }
    }
}
