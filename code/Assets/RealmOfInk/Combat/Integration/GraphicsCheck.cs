using System;
using System.Collections;
using System.IO;
using RealmOfInk.Shared;
using UnityEngine;
using Unity.Collections;
using RealmOfInk.Spatial;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Combat.Integration
{
    // Opt-in standalone regression. Use normal scenes, cameras and shadow provider.
    public sealed class GraphicsCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();
            if(Application.isEditor || (Array.IndexOf(args,"-graphicsSmoke")<0 && Array.IndexOf(args,"-stormFilm")<0)) return;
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
            if(Time.realtimeSinceStartup>90) Application.Quit(1);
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

        static float MixFrame(BinaryWriter output)
        {
            int count=AudioRenderer.GetSampleCountForCaptureFrame()*2;
            using var pcm=new NativeArray<float>(count,Allocator.Temp);
            if(!AudioRenderer.Render(pcm)) throw new InvalidOperationException("Audio render failed");
            float peak=0;
            foreach(var value in pcm)
            {
                peak=Mathf.Max(peak,Mathf.Abs(value));
                output?.Write(value);
            }
            return peak;
        }

        IEnumerator Record(CombatJourney journey,Vector2[] stroke,Vector2[] spark)
        {
            string folder=Path.Combine(Application.persistentDataPath,"Kangleyuan","StormFilm");
            Directory.CreateDirectory(folder);
            var rgb=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            using var file=new BinaryWriter(File.Create(Path.Combine(folder,"mix.f32")));
            float peak=0;
            try
            {
                var orbit=FindFirstObjectByType<OrbitCamera>();
                var loop=new Vector2[65];
                for(int k=0;k<loop.Length;k++)
                {
                    float angle=k*Mathf.PI/32;
                    loop[k]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*120;
                }
                for(int i=0;i<480;i++)
                {
                    if(i==7 || i==167 || i==213) journey.DrawForCheck(stroke,spark);
                    if(i>=37 && i<47) orbit.Turn(-1.04f,-.55f);
                    if(i==52) journey.DrawForCheck(new[]{Vector2.left*100,Vector2.right*100});
                    if(i==110) journey.DrawForCheck(loop);
                    if(i>=87 && i<97) orbit.Turn(1.04f,.55f);
                    if(i==245) journey.StartDemo();
                    yield return end;
                    RenderView();
                    var previous=RenderTexture.active;
                    RenderTexture.active=target;
                    rgb.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                    RenderTexture.active=previous;
                    File.WriteAllBytes(Path.Combine(folder,$"{i:D4}.jpg"),rgb.EncodeToJPG(93));
                    peak=Mathf.Max(peak,MixFrame(file));
                }
                Debug.Log($"Storm film samples={AudioSettings.outputSampleRate} peak={peak:F4}");
            }
            finally
            {
                AudioRenderer.Stop();
                Destroy(rgb);
            }
            Application.Quit(peak>.001f?0:1);
        }

        IEnumerator Start()
        {
            target=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);
            yield return new WaitUntil(()=>Ready());
            var j=Ready();
            if(!j.FirstPerson) throw new InvalidOperationException("Expected first-person entry");
            var bolt=new[]{new Vector2(0,0),new Vector2(-96,120),new Vector2(-12,104),new Vector2(-124,262)};
            var spark=new[]{new Vector2(-12,104),new Vector2(63,121),new Vector2(43,147)};
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-stormFilm")>=0)
            {
                Time.captureFramerate=30;
                AudioRenderer.Start();
                yield return Record(j,bolt,spark);
                yield break;
            }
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
            j.Reflection=true;
            Time.captureFramerate=30;
            AudioRenderer.Start();
            if(!j.DrawForCheck(bolt,spark)) throw new InvalidOperationException("Stroke was dropped");
            float elapsedInk=0,peak=0;
            while(elapsedInk<.27f)
            {
                yield return end;
                RenderView();
                peak=Mathf.Max(peak,MixFrame(null));
                elapsedInk+=Time.unscaledDeltaTime;
            }
            if(j.InkTriangles!=90 || j.Fragments!=0 || j.Impacts!=0) throw new InvalidOperationException("Premature impact or invalid mesh");
            yield return Frame("Freehand");
            for(int k=0;k<20;k++) { yield return end; peak=Mathf.Max(peak,MixFrame(null)); }
            if(j.LastTarget!=5 || j.Impacts!=1 || j.Fragments!=0) throw new InvalidOperationException($"Expected crow, hit {j.LastTarget}");
            FindFirstObjectByType<OrbitCamera>().Turn(-9.3f,0);
            yield return end;
            if(!j.DrawForCheck(bolt,spark)) throw new InvalidOperationException("Second stroke dropped");
            for(int k=0;k<32 && j.Impacts<2;k++) { yield return end; peak=Mathf.Max(peak,MixFrame(null)); }
            if(j.Impacts!=2 || j.LastTarget<6 || j.LastTarget>=12 || j.Fragments!=0)
                throw new InvalidOperationException($"Expected foreground meteor, hit {j.LastTarget}");
            for(int k=0;k<13;k++) { yield return end; MixFrame(null); }
            FindFirstObjectByType<OrbitCamera>().Turn(-1.1f,-5.5f);
            yield return end;
            int meshCount=j.InkTriangles;
            if(!j.DrawForCheck(new[]{Vector2.left*100,Vector2.right*100})) throw new InvalidOperationException("Third stroke dropped");
            for(int k=0;k<42 && j.Impacts<3;k++) { yield return end; peak=Mathf.Max(peak,MixFrame(null)); }
            AudioRenderer.Stop();
            if(j.Impacts!=3 || j.Fragments!=6 || j.InkTriangles!=18) throw new InvalidOperationException($"Expected one floor, hit {j.LastTarget} detached={j.Fragments}");
            Debug.Log($"Graphics sketch triangles={meshCount} detached={j.Fragments} audioPeak={peak:F4}");
            for(int k=0;k<6;k++) yield return end;
            yield return Frame("Impact");
            Time.captureFramerate=0;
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
