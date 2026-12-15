using UnityEngine;
using RealmOfInk.Shared;
using RealmOfInk.NPR.Rendering;

namespace RealmOfInk.NPR
{
    public sealed class NprDebugModule : MonoBehaviour, IDebugModule
    {
        [SerializeField] private Material[] targetMaterials;
        [SerializeField] private InkRenderSettings settings;
        [SerializeField] private bool visibleByDefault;

        private bool _visible;
        private int _transitionId;
        private int _shadowStrengthId;
        private int _outlineStrengthId;
        private int _paperStrengthId;

        public string Id => "npr.debug";
        public string DisplayName => "04 NPR 水墨调试";

        private void Awake()
        {
            _visible = visibleByDefault;
            _transitionId = Shader.PropertyToID("_InkTransition");
            _shadowStrengthId = Shader.PropertyToID("_ShadowStrength");
            _outlineStrengthId = Shader.PropertyToID("_OutlineStrength");
            _paperStrengthId = Shader.PropertyToID("_PaperStrength");
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
        }

        private Material FirstValidMaterial()
        {
            if (settings != null && settings.inkMaterial != null) return settings.inkMaterial;
            if (targetMaterials == null) return null;
            foreach (var mat in targetMaterials)
            {
                if (mat != null) return mat;
            }
            return null;
        }

        private void OnGUI()
        {
            if (!_visible) return;
            Material mat = FirstValidMaterial();

            GUILayout.BeginArea(new Rect(16, 192, 320, 210), GUI.skin.box);
            GUILayout.Label($"{DisplayName} ({Id})");

            if (mat == null)
            {
                GUILayout.Label("未绑定有效 NPR 材质");
                GUILayout.EndArea();
                return;
            }

            if (mat.HasProperty(_transitionId))
            {
                float v = settings != null ? settings.inkTransition : mat.GetFloat(_transitionId);
                float next = GUILayout.HorizontalSlider(v, 0f, 1f);
                GUILayout.Label($"墨韵过渡 _InkTransition: {next:F2}");
                if (!Mathf.Approximately(v, next))
                {
                    if (settings != null) settings.inkTransition = next;
                    else mat.SetFloat(_transitionId, next);
                }
            }

            if (mat.HasProperty(_shadowStrengthId))
            {
                float v = mat.GetFloat(_shadowStrengthId);
                float next = GUILayout.HorizontalSlider(v, 0f, 1f);
                GUILayout.Label($"自定义阴影 _ShadowStrength: {next:F2}");
                if (!Mathf.Approximately(v, next)) mat.SetFloat(_shadowStrengthId, next);
            }

            if (mat.HasProperty(_outlineStrengthId))
            {
                float v = mat.GetFloat(_outlineStrengthId);
                float next = GUILayout.HorizontalSlider(v, 0f, 1f);
                GUILayout.Label($"水墨轮廓 _OutlineStrength: {next:F2}");
                if (!Mathf.Approximately(v, next)) mat.SetFloat(_outlineStrengthId, next);
            }

            if (mat.HasProperty(_paperStrengthId))
            {
                float v = mat.GetFloat(_paperStrengthId);
                float next = GUILayout.HorizontalSlider(v, 0f, 1f);
                GUILayout.Label($"宣纸纹理 _PaperStrength: {next:F2}");
                if (!Mathf.Approximately(v, next)) mat.SetFloat(_paperStrengthId, next);
            }

            GUILayout.EndArea();
        }
    }
}
