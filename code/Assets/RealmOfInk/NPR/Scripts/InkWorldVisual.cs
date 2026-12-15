
using UnityEngine;
using RealmOfInk.Shared;
using RealmOfInk.NPR.Rendering;

namespace RealmOfInk.NPR
{
    public class InkWorldVisual : MonoBehaviour, IWorldVisual
    {
        [SerializeField] private InkRenderSettings settings;
        [SerializeField] private Material[] targetMaterials;
        [SerializeField] private string progressProperty = "_InkTransition";
        [SerializeField] private string originProperty = "_TransitionOrigin";

        public void SetTransition(WorldTransition transition)
        {
            float p = Mathf.Clamp01(transition.Progress);
            float inkFactor;

            if (transition.Target == WorldKind.Ink &&
                transition.From != WorldKind.Ink)
                inkFactor = p;
            else if (transition.From == WorldKind.Ink &&
                     transition.Target != WorldKind.Ink)
                inkFactor = 1f - p;
            else
                inkFactor = transition.Target == WorldKind.Ink ? 1f : 0f;

            if (settings != null)
            {
                settings.inkTransition = inkFactor;
                settings.transitionOrigin = transition.Origin;
            }
            if (targetMaterials == null) return;
            foreach (var material in targetMaterials)
            {
                if (material == null) continue;
                if (material.HasProperty(progressProperty)) material.SetFloat(progressProperty, inkFactor);
                if (material.HasProperty(originProperty)) material.SetVector(originProperty, transition.Origin);
            }
        }
    }
}
