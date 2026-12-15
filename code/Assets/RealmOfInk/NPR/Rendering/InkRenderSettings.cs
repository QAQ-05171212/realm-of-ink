
using UnityEngine;

namespace RealmOfInk.NPR.Rendering
{
    [CreateAssetMenu(
        fileName = "InkRenderSettings",
        menuName = "RealmOfInk/NPR/Render Settings"
    )]
    public sealed class InkRenderSettings : ScriptableObject
    {
        [Header("Transition")]
        [Range(0f, 1f)]
        public float inkTransition;

        public Vector3 transitionOrigin;

        [Min(0.01f)]
        public float transitionRadius = 32f;

        [Min(0.01f)]
        public float transitionFeather = 1.2f;

        [Header("Rendering")]
        public LayerMask inkLayerMask;

        public Material inkMaterial;

        public Material compositeMaterial;
    }
}
