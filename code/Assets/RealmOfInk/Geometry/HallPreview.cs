using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Geometry
{
    // Install the detailed facade without touching the prefab or colliders.
    public sealed class HallPreview : MonoBehaviour
    {
        // sceneLoaded precedes CourtyardTrialDriver.Start, including additive CombatJourney loads.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        private static void Install(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != "Assets/RealmOfInk/Scenes/MainGame.unity") return;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != "Courtyard") continue;
                var hall = root.transform.Find("HuaishiHall");
                if (hall && !hall.GetComponent<HallPreview>())
                    hall.gameObject.AddComponent<HallPreview>();
                if (!root.GetComponent<CampusLandscape>())
                    root.AddComponent<CampusLandscape>();
            }
        }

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
