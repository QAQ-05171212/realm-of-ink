using System;
using System.Collections;
using System.IO;
using RealmOfInk.Shared;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Combat.Integration
{
    // Opt-in standalone regression. Use normal scenes, cameras and shadow provider.
    public sealed class GraphicsCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if(Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(),"-graphicsSmoke")<0) return;
            Application.runInBackground=true;
            var runner=new GameObject("Graphics check");
            DontDestroyOnLoad(runner);
            runner.AddComponent<GraphicsCheck>();
        }

        static CombatJourney Ready()
        {
            var j=FindFirstObjectByType<CombatJourney>();
            return j && j.State==CombatJourney.Phase.Courtyard ? j : null;
        }

        void Update()
        {
            if(Time.realtimeSinceStartup>60) Application.Quit(1);
        }

        readonly WaitForEndOfFrame end=new();
        RenderTexture target;

        void RenderView()
        {
            var camera=Camera.allCameras[0];
            var previous=camera.targetTexture;
            try
            {
                camera.targetTexture=target;
                camera.Render();
            }
            finally { camera.targetTexture=previous; }
        }

        IEnumerator Frame(string label)
        {
            yield return end;
            RenderView();
            var previous=RenderTexture.active;
            var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                frame.Apply(false);
            }
            finally { RenderTexture.active=previous; }
            string folder=Path.Combine(Application.persistentDataPath,"Kangleyuan");
            Directory.CreateDirectory(folder);
            var file=Path.Combine(folder,label+".png");
            File.WriteAllBytes(file,frame.EncodeToPNG());
            Destroy(frame);
            Debug.Log("Graphics frame "+file);
        }

        IEnumerator Start()
        {
            target=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);
            yield return new WaitUntil(()=>Ready());
            var j=Ready();
            if(!j.FirstPerson) throw new InvalidOperationException("Expected first-person entry");
            foreach(bool reflection in new[]{true,false})
            {
                j.Reflection=reflection;
                for(int k=0;k<30;k++) { yield return end; RenderView(); }
                var samples=new float[120];
                double start=Time.realtimeSinceStartupAsDouble;
                for(int k=0;k<samples.Length;k++)
                {
                    yield return end;
                    RenderView();
                    samples[k]=Time.unscaledDeltaTime*1000;
                }
                double elapsed=Time.realtimeSinceStartupAsDouble-start;
                Array.Sort(samples);
                Debug.Log($"Graphics reflection={reflection} samples={samples.Length} meanMs={1000*elapsed/samples.Length:F2} p95Ms={samples[113]:F2}");
                yield return Frame(reflection?"RainOn":"RainOff");
            }
            LabNavigation.Open("SpaceLab");
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="SpaceLab");
            yield return null;
            yield return Frame("SpaceLab");
            var nav=FindFirstObjectByType<LabNavigation>();
            nav.Go("LightingShadowLab");
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="LightingShadowLab");
            yield return null;
            yield return Frame("LightingShadowLab");
            bool valid=false;
            foreach(var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if(behaviour is IShadowProvider p && p.TryGetFrame(out var shadow) && shadow.DepthTexture)
                {
                    Debug.Log($"Graphics depth {shadow.DepthTexture.width}x{shadow.DepthTexture.height} bias={shadow.DepthBias}");
                    var previous=RenderTexture.active;
                    var depth=(RenderTexture)shadow.DepthTexture;
                    var readback=new Texture2D(depth.width,depth.height,TextureFormat.RFloat,false,true);
                    try
                    {
                        RenderTexture.active=depth;
                        readback.ReadPixels(new Rect(0,0,depth.width,depth.height),0,0,false);
                        var values=readback.GetRawTextureData<float>();
                        // The 30 m ground can fill the entire 16 m light frustum.
                        // Look for depth discontinuities at the sphere and cube silhouettes.
                        float near=1,far=0;
                        int edges=0;
                        for(int i=0;i<values.Length;i++)
                        {
                            float z=values[i];
                            if(!(z>=0 && z<=1)) throw new InvalidDataException("Invalid light depth");
                            near=Mathf.Min(near,z);
                            far=Mathf.Max(far,z);
                            if(i%depth.width!=0 && Mathf.Abs(z-values[i-1])>.01f) edges++;
                        }
                        Debug.Log($"Graphics depth range {near:F4} to {far:F4} edges={edges}");
                        valid=far-near>.01f && edges>0;
                    }
                    finally { RenderTexture.active=previous; Destroy(readback); }
                }
            }
            if(!valid) throw new InvalidOperationException("Missing shadow depth");
            nav.Go("CombatJourney");
            yield return new WaitUntil(()=>Ready());
            yield return null;
            if(!Ready().FirstPerson || Camera.allCamerasCount!=1) throw new InvalidOperationException("Invalid return");
            RenderTexture.ReleaseTemporary(target);
            Debug.Log("Graphics smoke PASS");
            Application.Quit(0);
        }
    }
}
