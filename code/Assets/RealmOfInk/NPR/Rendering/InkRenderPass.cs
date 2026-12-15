
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

namespace RealmOfInk.NPR.Rendering
{
    public sealed class InkRenderPass : ScriptableRenderPass
    {
        private static readonly int InkTextureId = Shader.PropertyToID("_InkTexture");
        private static readonly int TransitionId = Shader.PropertyToID("_InkTransition");
        private static readonly int OriginId = Shader.PropertyToID("_TransitionOrigin");
        private static readonly int RadiusId = Shader.PropertyToID("_TransitionRadius");
        private static readonly int FeatherId = Shader.PropertyToID("_TransitionFeather");

        private InkRenderSettings settings;

        public void Setup(InkRenderSettings newSettings)
        {
            settings = newSettings;
        }

        public override void RecordRenderGraph(
            RenderGraph renderGraph,
            ContextContainer frameData)
        {
            if (settings == null || settings.inkMaterial == null ||
                settings.compositeMaterial == null)
                return;

            var resources = frameData.Get<UniversalResourceData>();
            var cameraData = frameData.Get<UniversalCameraData>();

            if (resources.isActiveTargetBackBuffer ||
                !resources.activeColorTexture.IsValid() ||
                !resources.activeDepthTexture.IsValid())
                return;

            settings.inkMaterial.SetFloat(TransitionId, settings.inkTransition);
            settings.inkMaterial.SetVector(OriginId, settings.transitionOrigin);
            settings.inkMaterial.SetFloat(RadiusId, settings.transitionRadius);
            settings.inkMaterial.SetFloat(FeatherId, settings.transitionFeather);

            var renderers = new List<Renderer>();
            var planes = GeometryUtility.CalculateFrustumPlanes(cameraData.camera);
            var allRenderers = Object.FindObjectsByType<Renderer>(
                FindObjectsSortMode.None
            );

            foreach (var renderer in allRenderers)
            {
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                    continue;

                int layer = renderer.gameObject.layer;
                if ((settings.inkLayerMask.value & (1 << layer)) == 0)
                    continue;

                if (!GeometryUtility.TestPlanesAABB(planes, renderer.bounds))
                    continue;

                renderers.Add(renderer);
            }

            var colorDesc = renderGraph.GetTextureDesc(resources.activeColorTexture);
            colorDesc.name = "_ROI_InkColor";
            colorDesc.clearBuffer = true;
            colorDesc.clearColor = Color.clear;

            var inkTexture = renderGraph.CreateTexture(colorDesc);

            using (var builder = renderGraph.AddRasterRenderPass<InkPassData>(
                "ROI Ink NPR",
                out var passData))
            {
                passData.renderers = renderers.ToArray();
                passData.material = settings.inkMaterial;

                builder.SetRenderAttachment(inkTexture, 0);
                builder.SetRenderAttachmentDepth(
                    resources.activeDepthTexture,
                    AccessFlags.Read
                );
                builder.SetGlobalTextureAfterPass(inkTexture, InkTextureId);

                builder.SetRenderFunc((InkPassData data, RasterGraphContext context) =>
                {
                    context.cmd.ClearRenderTarget(
                        RTClearFlags.Color,
                        Color.clear,
                        1f,
                        0
                    );

                    foreach (var renderer in data.renderers)
                    {
                        if (renderer == null)
                            continue;

                        int subMeshCount = renderer is SkinnedMeshRenderer skinned
                            ? skinned.sharedMesh.subMeshCount
                            : renderer.GetComponent<MeshFilter>()?.sharedMesh?.subMeshCount ?? 1;

                        for (int i = 0; i < subMeshCount; i++)
                        {
                            context.cmd.DrawRenderer(
                                renderer,
                                data.material,
                                i,
                                0
                            );
                        }
                    }
                });
            }

            var outputDesc = renderGraph.GetTextureDesc(resources.activeColorTexture);
            outputDesc.name = "_ROI_Composite";
            var outputTexture = renderGraph.CreateTexture(outputDesc);

            var blitParameters = new RenderGraphUtils.BlitMaterialParameters(
                resources.activeColorTexture,
                outputTexture,
                settings.compositeMaterial,
                0
            );

            renderGraph.AddBlitPass(
                blitParameters,
                "ROI Ink Composite"
            );

            renderGraph.AddCopyPass(
                outputTexture,
                resources.activeColorTexture,
                passName: "ROI Composite To Camera"
            );
        }

        public void Dispose()
        {
        }

        private sealed class InkPassData
        {
            public Renderer[] renderers;
            public Material material;
        }
    }
}
