using RealmOfInk.Shared;
using UnityEngine;

namespace RealmOfInk.Shadow
{
    public sealed class ShadowLabControls : MonoBehaviour, IDebugModule
    {
        [SerializeField] private CustomShadowMap provider;
        [SerializeField] private Transform blocker;
        [SerializeField] private Material depthPreview;
        private bool visible = true, showDepth = true, animateLight, animateBlocker;
        private float lightAngle = -30, blockerX;
        public string Id => "task05-shadow";
        public string DisplayName => "Custom Shadow Mapping";
        public void SetVisible(bool value) { visible = value; }
        public void Configure(CustomShadowMap map, Transform movingBlocker, Material preview) { provider = map; blocker = movingBlocker; depthPreview = preview; }
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8)) showDepth = !showDepth;
            if (animateLight) lightAngle += 22 * Time.deltaTime;
            if (animateBlocker) blockerX = Mathf.Sin(Time.time) * 2;
            if (provider != null && provider.Source != null) provider.Source.transform.rotation = Quaternion.Euler(50, lightAngle, 0);
            if (blocker != null) blocker.position = new Vector3(blockerX, 1.3f, 0);
        }
        private void OnGUI()
        {
            if (!visible || provider == null) return;
            GUILayout.BeginArea(new Rect(16, 16, 330, 430), GUI.skin.box);
            GUILayout.Label("05 / Independent Shadow Mapping");
            if (GUILayout.Button("Resolution: " + provider.Resolution))
                provider.Resolution = provider.Resolution >= 2048 ? 256 : provider.Resolution * 2;
            GUILayout.Label("Depth bias: " + provider.Bias.ToString("F5"));
            provider.Bias = GUILayout.HorizontalSlider(provider.Bias, 0, .02f);
            GUILayout.Label("Slope bias: " + provider.SlopeBias.ToString("F5"));
            provider.SlopeBias = GUILayout.HorizontalSlider(provider.SlopeBias, 0, .01f);
            if (GUILayout.Button("PCF: " + (2 * provider.FilterRadius + 1) + " x " + (2 * provider.FilterRadius + 1)))
                provider.FilterRadius = (provider.FilterRadius + 1) % 3;
            animateLight = GUILayout.Toggle(animateLight, "Move light");
            lightAngle = GUILayout.HorizontalSlider(lightAngle, -180, 180);
            animateBlocker = GUILayout.Toggle(animateBlocker, "Move occluder");
            blockerX = GUILayout.HorizontalSlider(blockerX, -3, 3);
            showDepth = GUILayout.Toggle(showDepth, "F8 / View independent depth");
            GUILayout.Label("Draws: " + provider.DrawCount + " / CPU submit: " + provider.CpuSubmissionMilliseconds.ToString("F3") + " ms (not GPU)");
            if (showDepth && provider.TryGetFrame(out ShadowFrame frame))
            {
                Rect rect = GUILayoutUtility.GetRect(160, 160);
                rect.width = rect.height = 160;
                if (Event.current.type == EventType.Repaint && depthPreview != null)
                    Graphics.DrawTexture(rect, frame.DepthTexture, depthPreview);
            }
            GUILayout.EndArea();
        }
    }
}
