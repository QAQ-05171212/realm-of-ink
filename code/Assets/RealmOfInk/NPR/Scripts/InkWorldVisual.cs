
using UnityEngine;
using RealmOfInk.Shared;
using RealmOfInk.NPR.Rendering;

namespace RealmOfInk.NPR
{
    public class InkWorldVisual : MonoBehaviour, IWorldVisual
    {
        [SerializeField] private InkRenderSettings settings;

        public void SetTransition(WorldTransition transition)
        {
            if (settings == null) return;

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

            settings.inkTransition = inkFactor;
            settings.transitionOrigin = transition.Origin;
        }
    }
}
