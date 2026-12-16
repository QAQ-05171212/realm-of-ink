using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Combat.Integration
{
    // Keep the two independently authored labs intact. Switching scenes resets
    // the journey, so lab shortcuts are offered at the opening, before casting.
    public sealed class LabNavigation : MonoBehaviour
    {
        public static void Open(string scene)
        {
            var nav=new GameObject("Lab navigation").AddComponent<LabNavigation>();
            DontDestroyOnLoad(nav.gameObject);
            nav.Go(scene);
        }

        bool loading;
        internal void Go(string scene)
        {
            if(loading) return;
            loading=true;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SceneManager.LoadSceneAsync(scene).completed+=_=>{
                loading=false;
                if(scene=="CombatJourney") Destroy(gameObject);
            };
        }

        void Update()
        {
            if(Input.GetKeyDown(KeyCode.F1)) Go("CombatJourney");
            else if(Input.GetKeyDown(KeyCode.F3)) Go("SpaceLab");
            else if(Input.GetKeyDown(KeyCode.F4)) Go("LightingShadowLab");
        }

        void OnGUI()
        {
            if(!loading && GUI.Button(new Rect(Screen.width-194,Screen.height-42,178,32),"F1   /   Realm of Ink"))
                Go("CombatJourney");
        }
    }
}
