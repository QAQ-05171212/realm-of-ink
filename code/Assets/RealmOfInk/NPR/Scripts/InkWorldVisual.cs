using UnityEngine;
using RealmOfInk.Shared;

namespace RealmOfInk.NPR
{
    public class InkWorldVisual : MonoBehaviour, IWorldVisual
    {
        [SerializeField] private Material[] targetMaterials;
        [SerializeField] private string progressProperty = "_InkTransition";
        [SerializeField] private string originProperty = "_TransitionOrigin";

        private int _progressId;
        private int _originId;

        private void Awake()
        {
            _progressId = Shader.PropertyToID(progressProperty);
            _originId = Shader.PropertyToID(originProperty);
        }

        public void SetTransition(WorldTransition transition)
        {
            float p = Mathf.Clamp01(transition.Progress);
            float inkFactor;

            if (transition.Target == WorldKind.Ink && transition.From != WorldKind.Ink)
                inkFactor = p;
            else if (transition.From == WorldKind.Ink && transition.Target != WorldKind.Ink)
                inkFactor = 1f - p;
            else
                inkFactor = transition.Target == WorldKind.Ink ? 1f : 0f;

            if (targetMaterials == null) return;
            foreach (var mat in targetMaterials)
            {
                if (mat == null) continue;
                if (mat.HasProperty(_progressId)) mat.SetFloat(_progressId, inkFactor);
                if (mat.HasProperty(_originId)) mat.SetVector(_originId, transition.Origin);
            }
        }
    }
}