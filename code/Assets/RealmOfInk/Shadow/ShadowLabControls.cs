using RealmOfInk.Shared;
using UnityEngine;

namespace RealmOfInk.Shadow
{
    public sealed class ShadowLabControls : MonoBehaviour, IDebugModule
    {
        [SerializeField] private CustomShadowMap provider;
        [SerializeField] private Transform blocker;
        [SerializeField] private Material depthPreview;
        [SerializeField] private Renderer receiver;
        [SerializeField] private Material comparisonMaterial;
        [SerializeField] private bool driveLight = true;
        private Material originalMaterial;
        private bool comparing;
        private bool visible = true, showDepth = true, animateLight, animateBlocker;
        private bool externalLight;
        private float lightAngle = -30, blockerX;
        private Vector3 blockerOrigin;
        public string Id => "task05-shadow";
        public string DisplayName => "Custom Shadow Mapping";
        public void SetVisible(bool value) { visible = value; }
        public void Configure(CustomShadowMap map, Transform movingBlocker, Material preview,
            Renderer target = null, Material comparison = null, bool externalLight = false)
        {
            SetComparison(false);
            provider = map; blocker = movingBlocker; depthPreview = preview;
            receiver = target; comparisonMaterial = comparison;
            this.externalLight = externalLight;
            blockerX = 0;
            if (blocker != null) blockerOrigin = blocker.position;
        }

        private void Awake()
        {
            // Existing scenes deserialize the fields without calling Configure.
            if (blocker != null) blockerOrigin = blocker.position;
        }

        public float BlockerOffset
        {
            get => blockerX;
            set => blockerX = Mathf.Clamp(value, externalLight ? -.8f : -3f, 3f);
        }

        public bool DepthVisible => showDepth;

        public bool SetComparison(bool useComparison)
        {
            if (useComparison && (receiver == null || comparisonMaterial == null)) return false;
            if (comparing == useComparison) return true;
            if (useComparison)
            {
                originalMaterial = receiver.sharedMaterial;
                receiver.sharedMaterial = comparisonMaterial;
            }
            else
            {
                if (receiver != null) receiver.sharedMaterial = originalMaterial;
                originalMaterial = null;
            }
            comparing = useComparison;
            return true;
        }

        private void OnDisable()
        {
            SetComparison(false);
            if (provider != null) provider.BypassSampling = false;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8)) showDepth = !showDepth;
            if (!externalLight && driveLight && provider != null && provider.Source != null)
            {
                if (animateLight) lightAngle = Mathf.DeltaAngle(0, lightAngle + 22 * Time.deltaTime);
                provider.Source.transform.rotation = Quaternion.Euler(50, lightAngle, 0);
            }
            if (animateBlocker)
                BlockerOffset = externalLight ? 1 + 1.8f * Mathf.Sin(Time.time) : 2 * Mathf.Sin(Time.time);
            if (blocker != null) blocker.position = blockerOrigin + Vector3.right * blockerX;
        }
        private void OnGUI()
        {
            if (!visible || provider == null) return;
            GUILayout.BeginArea(new Rect(16, 16, 330, 560), GUI.skin.box);
            GUILayout.Label(provider.TryGetFrame(out ShadowFrame frame) ?
                "05 / Depth ready (near 0, far 1)" : "05 / No depth available");
            if (externalLight)
                GUILayout.Label("03 + 05   /   Arrows: light    T: shading");
            else if (comparing || (comparisonMaterial != null && receiver != null))
                SetComparison(GUILayout.Toggle(comparing, "03 / Use comparison material"));
            else
                GUILayout.Label("05 receiver / no comparison assigned");
            provider.BypassSampling = !GUILayout.Toggle(!provider.BypassSampling, "Apply shadows to direct light");
            if (GUILayout.Button("Resolution: " + provider.Resolution))
                provider.Resolution = provider.Resolution >= 2048 ? 256 : provider.Resolution * 2;
            GUILayout.Label("Depth bias: " + provider.Bias.ToString("F5"));
            provider.Bias = GUILayout.HorizontalSlider(provider.Bias, 0, .02f);
            GUILayout.Label("Slope bias: " + provider.SlopeBias.ToString("F5"));
            provider.SlopeBias = GUILayout.HorizontalSlider(provider.SlopeBias, 0, .01f);
            if (GUILayout.Button("PCF: " + (2 * provider.FilterRadius + 1) + " x " + (2 * provider.FilterRadius + 1)))
                provider.FilterRadius = (provider.FilterRadius + 1) % 3;
            if (!externalLight) driveLight = GUILayout.Toggle(driveLight, "05 controls light direction");
            if (!externalLight && driveLight)
            {
                animateLight = GUILayout.Toggle(animateLight, "Move light");
                lightAngle = GUILayout.HorizontalSlider(lightAngle, -180, 180);
            }
            animateBlocker = GUILayout.Toggle(animateBlocker, "Move occluder");
            BlockerOffset = GUILayout.HorizontalSlider(blockerX, externalLight ? -.8f : -3f, 3f);
            showDepth = GUILayout.Toggle(showDepth, "F8 / View independent depth");
            GUILayout.Label("Draws: " + provider.DrawCount + " / CPU submit: " + provider.CpuSubmissionMilliseconds.ToString("F3") + " ms (not GPU)");
            if (showDepth && frame.DepthTexture != null)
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
