using System;
using System.Collections;
using RealmOfInk.Geometry;
using RealmOfInk.Shared;
using RealmOfInk.Space;
using RealmOfInk.Spatial;
using UnityEngine;
using UnityEngine.SceneManagement;
using V2 = System.Numerics.Vector2;

namespace RealmOfInk.Combat.Integration
{
    // The player build enters here. Opening MainGame directly keeps the standalone lab.
    [DefaultExecutionOrder(100)]
    public sealed class CombatJourney : MonoBehaviour
    {
        public CombatLab battle;
        public GameObject campusPrefab;
        public DrawFactory drawings;
        public SpacePickerComponent picker;
        public Shader effectShader; // Keep DrawnEffect's runtime Shader.Find in the player build.
        public enum Phase { Loading, Courtyard, Battle, Defeat, Cleared }
        public Phase State { get; private set; }
        public int Victories { get; private set; }
        public int Attempts { get; private set; }
        public float Peak { get; private set; }
        public bool Automatic { get; private set; }
        public event Action<string> Cleared;

        CourtyardTrialDriver trial;
        Scene courtyard;
        CombatRig walker;
        Studio art;
        EyeView eyes;
        Font signage;
        SkyRift rift;
        SkyRiftView sky;
        SigilReader reader;
        SketchLandscape landscape;
        bool showGraph, pencil, captureDemo;
        readonly System.Collections.Generic.HashSet<string> captured=new();
        float savedUntil;
        CourtyardBridge crossing;
        Vector3 previous;
        bool opened, smoke, lostOnce;
        float elapsed, stateTime;
        int completions;
        Font font;
        GUIStyle style;

        IEnumerator Start()
        {
            string[] args=Environment.GetCommandLineArgs();
            captureDemo=Array.IndexOf(args,"-journeyFrames")>=0;
            smoke=Array.IndexOf(args,"-journeySmoke")>=0;
            Automatic=smoke || Array.IndexOf(args,"-journeyDemo")>=0;
            FirstPerson=!Application.isEditor && !Automatic;
            if(Automatic) Application.runInBackground=true;
            art=new Studio(battle.pigment);
            eyes=new EyeView(art);
            signage=ChineseHudFont.Create(80);
            battle.ConfigureDrawing(picker,drawings);
            battle.ExternalSettlement=true;
            ((ICombatEvents)battle).BossDefeated+=OnDefeated;
            battle.DrawingAccepted+=OnDrawing;
            yield return EnterCourt();
        }

        IEnumerator EnterCourt()
        {
            Change(Phase.Loading);
            battle.gameObject.SetActive(false);
            if(courtyard.isLoaded)
            {
                trial.GateOpened-=OnGate;
                crossing.StrokeAccepted-=landscape.Rebuild;
                landscape.Dispose();
                sky.Mirror.Dispose();
                yield return SceneManager.UnloadSceneAsync(courtyard);
            }
            opened=false;
            Attempts=Victories=0;
            Peak=0;
            yield return SceneManager.LoadSceneAsync("MainGame",LoadSceneMode.Additive);
            courtyard=SceneManager.GetSceneByName("MainGame");
            var roots=courtyard.GetRootGameObjects();
            foreach(var root in roots)
                if(root.TryGetComponent(out CourtyardTrialDriver driver)) trial=driver;
            if(!trial) throw new InvalidOperationException("MainGame needs CourtyardTrialDriver.");
            trial.ShowHud=false;
            trial.GateOpened+=OnGate;
            trial.PlayerAnchor.GetComponent<Renderer>().enabled=false;
            previous=trial.PlayerAnchor.position;
            crossing=trial.GetComponent<CourtyardBridge>();
            if(!crossing) throw new InvalidOperationException("MainGame needs CourtyardBridge.");
            // The battle actor gains runtime children in Awake. A new walker avoids
            // cloning its entire animated rig on each replay.
            walker=new GameObject("Courtyard guardian").AddComponent<CombatRig>();
            SceneManager.MoveGameObjectToScene(walker.gameObject,courtyard);
            walker.Build(art);
            rift=new SkyRift();
            reader=new SigilReader();
            sky=new SkyRiftView(art,walker.transform,signage);
            landscape=new SketchLandscape(art,courtyard);
            crossing.StrokeAccepted+=landscape.Rebuild;
            trial.AwaitingAwakening=true;
            trial.SetFirstPerson(FirstPerson);
            walker.SetFirstPerson(FirstPerson);
            // MainGame resolves the camera in CourtyardTrialDriver.Start.
            if(!trial.View) yield return null;
            if(!trial.View) throw new InvalidOperationException("Missing courtyard camera");
            NightLens.Install(trial.View,walker.transform.Find("Falling stars"));
            Change(Phase.Courtyard);
        }

        public bool FirstPerson { get; private set; }

        internal bool Reflection
        {
            get=>sky.Mirror.Enabled;
            set=>sky.Mirror.Enabled=value;
        }

        public void ToggleView()
        {
            if(State==Phase.Loading || battle.Comparing || (State==Phase.Courtyard && crossing.Drawing)) return;
            FirstPerson=!FirstPerson;
            if(!FirstPerson) eyes.Hide();
            if(State==Phase.Courtyard)
            {
                trial.SetFirstPerson(FirstPerson);
                walker.SetFirstPerson(FirstPerson);
            }
            else battle.SetFirstPerson(FirstPerson);
        }

        public void StartDemo()
        {
            if(State==Phase.Courtyard && !crossing.Drawing) Automatic=true;
        }

        void OnGate(string id)
        {
            if(id!="courtyard-gate") return;
            opened=true;
            Debug.Log("Journey gate "+id);
        }

        void Change(Phase next)
        {
            State=next;
            stateTime=0;
            Debug.Log("Journey "+next);
        }

        void OnStarted(Encounter fight)
        {
            battle.SetFirstPerson(FirstPerson);
            Attempts++;
            Change(Phase.Battle);
        }

        void OnDrawing(DrawKind kind)
        {
            Debug.Log("Journey bound "+kind+" step="+battle.Steps);
        }

        void OnDefeated(string id)
        {
            if(State!=Phase.Battle || id!="kapok-court" || battle.Fight.State!=Beast.Dead) return;
            Victories++;
            completions++;
            Change(Phase.Cleared);
            Debug.Log($"Journey settlement id={id} wins={Victories} attempts={Attempts} steps={battle.Steps+1} "+
                      $"strokes={battle.ProjectedStrokes} bound={battle.BoundEntities} hurts={battle.Wounds}");
            Cleared?.Invoke(id);
        }

        void Capture(string label)
        {
            if(string.IsNullOrEmpty(label)) return;
            string folder=System.IO.Path.Combine(Application.persistentDataPath,"Kangleyuan");
            System.IO.Directory.CreateDirectory(folder);
            string file=System.IO.Path.Combine(folder,label+".png");
            if(captureDemo)
            {
                var camera=Camera.allCameras[0];
                var previousTarget=camera.targetTexture;
                var old=RenderTexture.active;
                var texture=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32);
                var pixels=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);
                try
                {
                    camera.targetTexture=texture;
                    camera.Render();
                    RenderTexture.active=texture;
                    pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0,false);
                    pixels.Apply(false);
                    System.IO.File.WriteAllBytes(file,pixels.EncodeToPNG());
                }
                finally
                {
                    camera.targetTexture=previousTarget;
                    RenderTexture.active=old;
                    RenderTexture.ReleaseTemporary(texture);
                    Destroy(pixels);
                }
            }
            else ScreenCapture.CaptureScreenshot(file);
            Debug.Log("Journey frame requested "+file);
        }

        void RecordDemo()
        {
            string frame=null;
            if(State==Phase.Courtyard)
            {
                if(!rift.Clear && rift.Wave==2 && rift.Flash>.1f) frame="01-Thunder";
                else if(rift.Clear && rift.Flash>.4f && rift.Flash<.7f) frame="02-Dragon";
                else if(crossing.Built && Peak>.45f && !opened) frame="03-Bridge";
                else if(opened && trial.CurrentTrial.Position.Y>3.6f) frame="04-Ink";
            }
            else if(State==Phase.Battle && battle.Playback && battle.Fight.State==Beast.Warn)
                frame=battle.Fight.Second ? "06-PhaseTwo" : "05-Guardian";
            else if(State==Phase.Cleared && stateTime>.8f) frame="07-Cleared";
            if(frame!=null && FirstPerson) frame+="Eye";
            if(frame!=null && captured.Add(frame)) Capture(frame);
        }

        void Update()
        {
            stateTime+=Time.deltaTime;
            elapsed+=Time.unscaledDeltaTime;
            if(smoke && elapsed>85) { Fail("timeout"); return; }
            if(State==Phase.Loading) return;
            if(Input.GetKeyDown(KeyCode.I)) ToggleView();
            if(smoke && completions==1 && !FirstPerson && State==Phase.Courtyard) ToggleView();
            if(captureDemo) RecordDemo();
            if(Input.GetKeyDown(KeyCode.F6))
            {
                Capture(DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                savedUntil=Time.unscaledTime+2;
            }
            if(State==Phase.Courtyard && trial.AwaitingAwakening && Input.GetKeyDown(KeyCode.F2))
            {
                Reflection=!Reflection;
                showGraph=true;
            }
            if(Input.GetKeyDown(KeyCode.G)) showGraph=!showGraph;
            if(Input.GetKeyDown(KeyCode.H))
            {
                pencil=!pencil;
                Shader.SetGlobalFloat("_KangyuanPencil",pencil?1:0);
            }
            if(State==Phase.Courtyard)
            {
                if(crossing.Drawing) return;
                if(!Automatic && !rift.Started && (Input.GetKeyDown(KeyCode.F3) || Input.GetKeyDown(KeyCode.F4)))
                {
                    eyes.Hide();
                    LabNavigation.Open(Input.GetKeyDown(KeyCode.F3)?"SpaceLab":"LightingShadowLab");
                    enabled=false;
                    return;
                }
                if(Input.GetKeyDown(KeyCode.F8)) StartDemo();
                var run=trial.CurrentTrial;
                bool autoCast=Automatic && stateTime>.65f;
                if(!rift.Clear || rift.Flash>0)
                {
                    reader.ReadInput(rift.Wave);
                    bool activate=autoCast || reader.Wave==rift.Wave;
                    if(rift.Advance(Mathf.Min(.1f,Time.deltaTime),activate || Input.GetKey(KeyCode.J),
                        activate || Input.GetKey(KeyCode.K),activate || Input.GetKey(KeyCode.L)) && rift.Clear)
                        Debug.Log("Journey awakening complete");
                    trial.AwaitingAwakening=!rift.Clear || rift.Flash>0;
                    if(!trial.AwaitingAwakening) trial.SetFirstPerson(FirstPerson);
                    if(trial.AwaitingAwakening) return;
                }
                if(!Automatic || run==null || stateTime<.65f) return;
                if(!crossing.Built && !crossing.BuildDemoBridge())
                {
                    Fail("bridge creation");
                    return;
                }
                // Feed normal movement and interaction requests to 01, never set completion or HP.
                if(!run.SealActive && run.Position.Y>=-2.15f && run.NearSeal) run.TryActivate(CourtyardFlow.Seal);
                else if(run.SealActive && !run.GateOpen && !run.Transitioning) run.TrySwitch();
                else
                {
                    float step=3.4f*Mathf.Min(.06f,Time.deltaTime);
                    if(Mathf.Abs(run.Position.X)>.01f)
                        run.Move(new V2(Mathf.Clamp(-run.Position.X,-step,step),0));
                    else run.Move(new V2(0,step));
                }
                return;
            }
            if(State==Phase.Battle && battle.Fight.Action==Move.Dead)
            {
                Change(Phase.Defeat);
                if(smoke && (battle.Wounds<1 || Victories!=0)) Fail("invalid defeat");
            }
            if(State==Phase.Defeat && stateTime>.8f && smoke)
            {
                lostOnce=true;
                battle.ResetTrial(true);
            }
            if(State==Phase.Cleared && stateTime>1.6f && smoke)
            {
                if(!lostOnce || Attempts!=(completions==1?2:1) || Victories!=1 ||
                   battle.ProjectedStrokes!=2 || battle.BoundEntities<2 || battle.HasDrawings ||
                   Peak<.55f || Camera.allCamerasCount!=1) { Fail("journey invariant"); return; }
                if(completions==1) { StartCoroutine(EnterCourt()); return; }
                Debug.Log("Journey smoke PASS: defeat, retry, victory, restart, victory");
                enabled=false;
                Application.Quit(0);
            }
            if(!smoke && !battle.Comparing && Input.GetKeyDown(KeyCode.Return) &&
               (State==Phase.Cleared || State==Phase.Defeat))
            {
                Automatic=false;
                StartCoroutine(EnterCourt());
            }
        }

        void OnDisable() => eyes?.Hide();
        void OnApplicationFocus(bool focused) { if(!focused) eyes?.Release(); }

        void LateUpdate()
        {
            if(eyes==null) return;
            if(FirstPerson && State==Phase.Battle && !battle.Comparing && battle.Mode==InputMode.Gameplay)
                eyes.Draw(battle.view,battle.Fight.Player,0,battle.Fight,!battle.Playback);
            else if(FirstPerson && State==Phase.Courtyard && trial.View && !crossing.Drawing)
                eyes.Draw(trial.View,trial.PlayerAnchor.position,rift.Flash,null,!Automatic);
            else eyes.Hide();
            if(State!=Phase.Courtyard || trial.CurrentTrial==null) return;
            Vector3 anchor=trial.PlayerAnchor.position;
            Vector3 feet=anchor-Vector3.up*.9f;
            Peak=Mathf.Max(Peak,feet.y);
            var delta=anchor-previous;
            delta.y=0;
            walker.Travel(feet+(trial.AwaitingAwakening?Vector3.up*160:Vector3.zero),delta,stateTime,Time.deltaTime,Mathf.Clamp01(rift.Flash*5));
            sky.Render(rift,stateTime,trial.SchoolTravel,trial.View);
            previous=anchor;
            if(!opened || !trial.CurrentTrial.Complete) return;
            Debug.Log($"Journey exit bridgePeak={Peak:F3} playerY={feet.y:F3}");
            foreach(var root in courtyard.GetRootGameObjects()) root.SetActive(false);
            // Awake initializes the lab. Count only the requested fight and subsequent retries.
            battle.Started-=OnStarted;
            battle.gameObject.SetActive(true);
            battle.Started+=OnStarted;
            battle.ResetTrial(Automatic && (!smoke || lostOnce));
        }

        void Fail(string reason)
        {
            Debug.LogError("Journey failure: "+reason);
            enabled=false;
            Application.Quit(1);
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat("_KangyuanPencil",0);
            if(crossing && landscape!=null) crossing.StrokeAccepted-=landscape.Rebuild;
            landscape?.Dispose();
            sky?.Mirror.Dispose();
            if(trial) trial.GateOpened-=OnGate;
            if(battle)
            {
                battle.Started-=OnStarted;
                battle.BossDefeated-=OnDefeated;
                battle.DrawingAccepted-=OnDrawing;
            }
            art?.Dispose();
            if(font) Destroy(font);
            if(signage) Destroy(signage);
        }

        void Text(float y,string text,int size,Color color)
        {
            style.fontSize=size;
            style.normal.textColor=color;
            GUI.Label(new Rect(0,y,1280,size+14),text,style);
        }

        void Band(float x,float y,float w,float h)
        {
            GUI.color=new Color(.035f,.077f,.125f,.94f);
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || battle.Comparing) return;
            if(style==null)
            {
                font=RealmOfInk.Shared.ChineseHudFont.Create(26);
                style=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
            }
            if(State==Phase.Courtyard && trial.AwaitingAwakening) reader.Paint();
            var matrix=GUI.matrix;
            float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*s)/2,(Screen.height-720*s)/2,0),Quaternion.identity,Vector3.one*s);
            Color gold=new Color(1,.75f,.36f), paper=new Color(1,.95f,.84f);
            if(State==Phase.Loading)
            {
                Band(0,0,1280,720);
                Text(315,"山河入墨    /    墨起康园",36,gold);
            }
            else if(State==Phase.Courtyard && trial.CurrentTrial!=null)
            {
                var run=trial.CurrentTrial;
                if(trial.AwaitingAwakening)
                {
                    Band(310,26,660,100);
                    Text(34,rift.Clear?"应龙降世    /    康园得守":$"康园 · 第十日    /    金乌 {3*(rift.Wave-1)}/9",25,gold);
                    Text(76,rift.Hint+(rift.Started && !rift.Clear ? $"    {rift.Window-rift.Age:F1} 秒" : ""),20,paper);
                    if(!rift.Started && !Automatic)
                    {
                        Band(377,592,526,34);
                        Text(593,"F2 雨庭反射    F3 空间实验室    F4 光影实验室    F8 演示",17,paper);
                    }
                    Band(0,631,1280,89);
                    Text(636,reader.Feedback+"    "+(rift.Clear?"九鸟归位":new[]{"","画 Z","画 V","画圆"}[rift.Wave]),19,gold);
                    Text(671,FirstPerson?"WASD 移动    鼠标转头    左键画印    Alt 光标    N 起伏    I 视角    G 算法    H 彩铅":"中山大学计算机学院  ·  东校园 2124  /  康园天隙    I 视角    G 算法    H 彩铅    F8 演示",19,paper);
                }
                else
                {
                Band(390,26,500,91);
                Text(34,"墨起康园    /    "+(run.GateOpen?"山海画境":"康园庭院"),24,gold);
                Text(75,trial.Objective(),19,paper);
                Band(0,657,1280,63);
                Text(671,Automatic?"自动演示    /    过桥、开门、红棉试炼":FirstPerson?"WASD 移动   鼠标转头   Alt 光标   N 起伏   I 视角   B 画桥   E 激活   R 入画   H 彩铅":"WASD 移动   Shift 疾行   右拖环视   I 视角   B 一笔成景   E 激活   R 入画   G 算法   H 彩铅   F8 演示",20,paper);
                }
            }
            else if(State!=Phase.Battle && stateTime>.52f)
            {
                bool won=State==Phase.Cleared;
                Band(330,227,620,250);
                Text(248,won?"万象归元":"试炼未竟",38,gold);
                Text(318,won?"镇灵兽吐出一颗种子。东校园窗外，木棉开了。":
                    battle.Fight.Second?"离开预警红圈，闪避藤蔓后用火系反击":"气血耗尽，闪避或结界可以抵挡地震",21,paper);
                Text(369,$"战斗 {battle.Steps/60f:F1} 秒     命中 {battle.Strikes} 次     受击 {battle.Wounds} 次     挑战 {Attempts} 次",18,gold);
                Text(418,"回车  重新游历       T  重试战斗       B  自动挑战",19,paper);
            }
            if(Time.unscaledTime<savedUntil) Text(610,"已请求留影  ·  Kangleyuan",18,gold);
            if(showGraph && crossing)
            {
                Band(18,287,415,202);
                style.alignment=TextAnchor.MiddleLeft;
                Text(294,"     中山大学计算机学院  ·  图形学实验",20,gold);
                if(State==Phase.Courtyard && trial.AwaitingAwakening)
                {
                    var mirror=sky.Mirror;
                    Text(330,"      F2  平面反射    "+(mirror.Enabled?$"{mirror.Width} × {mirror.Height}":"关闭"),17,paper);
                    Text(359,"      金乌   17,832 三角形    顶点翼展动画",17,paper);
                }
                else
                {
                Text(330,"      草图采样 "+crossing.Samples+" 点    →    近桥与远山",17,paper);
                Text(359,$"      桥面网格 {crossing.Vertices} 顶点   {crossing.Triangles} 三角形",17,paper);
                }
                Text(388,"      H  彩铅分层    "+(pencil?"轮廓 + 明暗 + 排线":"原色"),17,paper);
                Text(421,"      研究启发    高成英等（第一作者）",16,gold);
                Text(447,"      SketchyCOCO · CVPR 2020    PencilArt · 2018",16,paper);
                style.alignment=TextAnchor.MiddleCenter;
            }
            GUI.matrix=matrix;
        }
    }
}
