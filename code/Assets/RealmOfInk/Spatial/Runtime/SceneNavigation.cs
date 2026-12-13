using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Spatial
{
    public sealed class SceneNavigation : MonoBehaviour
    {
        private void Start() { Debug.Log("Realm of Ink: MainGame ready."); }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16,16,260,90),GUI.skin.box);
            GUILayout.Label("Realm of Ink | Integration Courtyard");
            if (GUILayout.Button("SpaceLab")) SceneManager.LoadScene("SpaceLab");
            GUILayout.EndArea();
        }
    }
}
