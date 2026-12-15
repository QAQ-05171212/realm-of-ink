using UnityEngine;

namespace RealmOfInk.Geometry
{
    // GeometryLab only. Install the detailed facade without touching the prefab or colliders.
    public sealed class HallPreview : MonoBehaviour
    {
        private MeshFilter filter;
        private MeshRenderer surface;
        private Mesh original, detail;
        private Material[] existing, finishes;

        private void Awake()
        {
            filter = GetComponent<MeshFilter>();
            surface = GetComponent<MeshRenderer>();
            original = filter.sharedMesh;
            existing = surface.sharedMaterials;
            detail = new HallGeometry().Build(out finishes);
            filter.sharedMesh = detail;
            surface.sharedMaterials = finishes;
        }

        private void OnDestroy()
        {
            if (filter && surface && filter.sharedMesh == detail)
            {
                filter.sharedMesh = original;
                surface.sharedMaterials = existing;
            }
            if (detail) Destroy(detail);
            if (finishes == null) return;
            for (int i=0; i<finishes.Length; i++)
            {
                if (i<4) Destroy(finishes[i].mainTexture);
                Destroy(finishes[i]);
            }
        }
    }
}
