
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RealmOfInk.NPR.Rendering
{
    public sealed class InkRenderFeature : ScriptableRendererFeature
    {
        [SerializeField] private InkRenderSettings settings;
        [SerializeField] private RenderPassEvent passEvent = RenderPassEvent.AfterRenderingOpaques;

        private InkRenderPass pass;

        public override void Create()
        {
            pass = new InkRenderPass();
            pass.renderPassEvent = passEvent;
        }

        public override void AddRenderPasses(
            ScriptableRenderer renderer,
            ref RenderingData renderingData)
        {
            if (settings == null || settings.inkMaterial == null ||
                settings.compositeMaterial == null)
                return;

            pass.Setup(settings);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            pass?.Dispose();
        }
    }
}
