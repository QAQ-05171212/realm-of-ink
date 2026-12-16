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
        Echoes sound;
        StormPack pack;
        float transit,arrival;
        int strikes,wounds;
        Transform companion,shadow;
        public int Fragments=>sky.Storm.Damage;
        public int InkTriangles=>sky.Storm.Triangles;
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
            sound=new Echoes(gameObject);
            if(!battle.view.GetComponent<AudioListener>()) battle.view.gameObject.AddComponent<AudioListener>();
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
                sky.Storm.Dispose();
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
            walker.transform.rotation=Quaternion.Euler(0,90,0);
            shadow=walker.transform.Find("Pigment");
            rift=new SkyRift();
            reader=new SigilReader();
            pack=null;
            transit=arrival=0;
            sky=new SkyRiftView(art,walker.transform,sound);
            companion=art.Model(walker.transform,"Campus relay",45,Vector3.zero);
            companion.gameObject.SetActive(false);
            landscape=new SketchLandscape(art,courtyard);
            crossing.StrokeAccepted+=landscape.Rebuild;
            trial.AwaitingAwakening=true;
            trial.SetFirstPerson(FirstPerson);
            walker.SetFirstPerson(FirstPerson);
            // MainGame resolves the camera in CourtyardTrialDriver.Start.
            if(!trial.View) yield return null;
            if(!trial.View) throw new InvalidOperationException("Missing courtyard camera");
            trial.View.farClipPlane=155;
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
            sound.Play("Gate");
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
            strikes=wounds=0;
            reader.Reset();
            battle.MultiSketch=false;
            sky.Storm.EnterArena(art,battle.transform,fight.Boss);
            battle.SetFirstPerson(FirstPerson);
            Attempts++;
            Change(Phase.Battle);
        }

        void OnDrawing(DrawKind kind)
        {
            sound.Play("Ink");
            Debug.Log("Journey bound "+kind+" step="+battle.Steps);
        }

        void OnDefeated(string id)
        {
            if(State!=Phase.Battle || id!="kapok-court" || battle.Fight.State!=Beast.Dead) return;
            sound.Play("Gate");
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
                if(pack!=null && pack.Age>.94f && pack.Age<1.38f) frame="08-Pack";
                else if(pack!=null && transit>.76f && transit<1.17f && trial.AwaitingAwakening) frame="09-Uplink";
                else if(!rift.Clear && rift.Wave==2 && rift.Flash>.1f) frame="01-Thunder";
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
            sound?.Tick(State==Phase.Courtyard);
            if(State!=Phase.Courtyard) Shader.SetGlobalVector("_CampusBase",Vector4.zero);
            if(State==Phase.Battle && (battle.Strikes>strikes || battle.Wounds>wounds))
            {
                sound.Boom(0,battle.Wounds>wounds || battle.Strikes-strikes>1);
                strikes=battle.Strikes;wounds=battle.Wounds;
            }
            elapsed+=Time.unscaledDeltaTime;
            if(smoke && elapsed>115) { Fail("timeout"); return; }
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
                if(trial.AwaitingAwakening)
                {
                    StormUpdate(autoCast);
                    return;
                }
                arrival+=Time.deltaTime;
                if(!Automatic || run==null || stateTime<.65f) return;
                if(!crossing.Built && !crossing.BuildDemoBridge())
                {
                    Fail("bridge creation");
                    return;
                }
                // Feed normal movement and interaction requests to 01, never set completion or HP.
                if(!run.GateOpen && run.Position.Y>=-2.15f && run.NearSeal) trial.Interact();
                else
                {
                    float step=3.4f*Mathf.Min(.06f,Time.deltaTime);
                    if(Mathf.Abs(run.Position.X)>.01f)
                        run.Move(new V2(Mathf.Clamp(-run.Position.X,-step,step),0));
                    else run.Move(new V2(0,step));
                }
                return;
            }
            if(State==Phase.Battle && !battle.Playback && !battle.Comparing && !battle.Fight.Finished)
            {
                reader.ReadInput(0);
                battle.MultiSketch=reader.Multi;
                if(reader.Cast) sky.Storm.Draw(reader,battle.view);
                sky.Storm.ArenaStep(battle.Fight,Time.deltaTime);
            }
            else if(State==Phase.Cleared && !battle.Playback) sky.Storm.ArenaStep(battle.Fight,Time.deltaTime);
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
            if(!smoke && !battle.Comparing && stateTime>.65f && Input.GetMouseButtonDown(0) && State==Phase.Defeat)
            {
                battle.ResetTrial(false);
                return;
            }
            if(!smoke && !battle.Comparing && stateTime>.65f && Input.GetMouseButtonDown(0) && State==Phase.Cleared)
            {
                Automatic=false;
                StartCoroutine(EnterCourt());
            }
        }

        public int Impacts=>sky.Storm.Impacts;
        public int LastTarget=>sky.Storm.LastTarget;
        public bool DrawForCheck(params Vector2[][] paths)
        {
            if(State!=Phase.Battle && (State!=Phase.Courtyard || !trial.AwaitingAwakening)) return false;
            if(!reader.Submit(rift.Wave,paths)) return false;
            sky.Storm.Draw(reader,State==Phase.Battle?battle.view:trial.View);
            return true;
        }

        void StormUpdate(bool autoCast)
        {
            float dt=Mathf.Min(.1f,Time.deltaTime);
            trial.DemoFlight=Automatic;
            trial.FreeSketch=reader.Multi;
            if(pack!=null && pack.Cleared)
            {
                transit+=dt;
                if(!trial.AvenueOpen)
                {
                    sound.Play("Gate",.55f);
                    sky.Storm.ResetWaves();
                    trial.OpenAvenue();
                    if(Automatic && !trial.Flying) trial.ToggleFlight();
                    reader.Reset();
                    companion.gameObject.SetActive(true);
                    Debug.Log($"Journey uplink towers={Fragments} life={pack.Life}");
                }
                return;
            }
            if(Input.GetMouseButtonDown(1)) sound.Play("Brush",.38f);
            reader.ReadInput(rift.Wave);
            if(reader.Cast && (pack==null || !pack.Failed)) sky.Storm.Draw(reader,trial.View);
            if(!rift.Clear || rift.Flash>0)
            {
                bool gold=rift.Gold;
                if(rift.Advance(dt,autoCast,autoCast,autoCast))
                {
                    sky.Storm.DrawnHit=false;
                    sky.Storm.BreakTower(rift.Last,rift.Last==0 || gold || rift.Clear);
                    if(rift.Clear)
                    {
                        sky.Storm.BreakTower(5,true);
                        Debug.Log("Journey awakening complete");
                    }
                }
                sky.Travel(dt,rift,null);
                return;
            }

            if(pack==null)
            {
                pack=new StormPack();
                reader.Reset();
                sound.Play("Call");
                Debug.Log("Journey storm pack 5");
            }
            if(pack.Failed)
            {
                if(Input.GetMouseButtonDown(0) || autoCast)
                {
                    reader.Reset();
                    sky.Storm.ResetWaves();
                    pack=new StormPack();
                }
                return;
            }
            if(autoCast && pack.Age<.15f && !trial.Flying) trial.ToggleFlight();
            float tempo=reader.Drawing || reader.Multi?.42f:1;
            int impacts=pack.Lost;
            pack.Step(dt*tempo,trial.SchoolTravel);
            if(pack.Lost>impacts) sound.Boom(0,pack.Impact>0);
            for(int i=0;i<5;i++) if(pack.Warning[i]==1) sound.Play("Call",.26f,(i-2)*.3f);
            sky.Travel(dt,rift,pack);
            if(pack.Failed || pack.Cleared || pack.Age<.5f) return;
            bool demo=autoCast && pack.Age>1.4f;
            if(!demo && (reader.Multi || !Input.GetMouseButton(0))) return;
            int index=pack.Aim(sky.Eye(trial.View),sky.LocalDirection(trial.View));
            bool pulse=demo && pack.Pulse<=0;
            if(!demo && (index<0 || Vector3.Distance(pack.Position[index],trial.SchoolTravel+Vector3.up*1.5f)>3.4f)) return;
            if(!pack.Cast(index,pulse,demo && pack.Parry<=0)) return;
            sky.Storm.Detonate(pack.Position[index],pulse || pack.Health[index]==0);
            if(pulse && Fragments<96) sky.Storm.BreakTower(Fragments<90?0:5,false);
        }

        void OnDisable() => eyes?.Hide();
        void OnApplicationFocus(bool focused) { if(!focused) eyes?.Release(); }

        void LateUpdate()
        {
            if(eyes==null) return;
            if(FirstPerson && State==Phase.Battle && !battle.Comparing && battle.Mode==InputMode.Gameplay)
                eyes.Draw(battle.view,battle.Fight.Body,0,battle.Fight,!battle.Playback && !reader.Multi);
            else if(FirstPerson && State==Phase.Courtyard && trial.View && !crossing.Drawing)
                eyes.Draw(trial.View,trial.PlayerAnchor.position,pack?.Strike??rift.Flash,null,!Automatic && !reader.Multi);
            else eyes.Hide();
            if(State!=Phase.Courtyard || trial.CurrentTrial==null) return;
            Vector3 anchor=trial.PlayerAnchor.position;
            Vector3 feet=anchor-Vector3.up*.9f;
            if(!trial.AwaitingAwakening) Peak=Mathf.Max(Peak,feet.y);
            var delta=anchor-previous;
            delta.y=0;
            bool flying=trial.Altitude>.1f;
            float lift=flying?.81f+.19f*Mathf.Sin(stateTime*6):Mathf.Clamp01(rift.Flash*5);
            walker.Travel(feet,delta,stateTime,Time.deltaTime,lift);
            if(shadow) shadow.gameObject.SetActive(!flying);
            if(!flying) sound.Walk(delta.magnitude,trial.AwaitingAwakening || feet.y<.18f);
            sky.Render(rift,stateTime,trial.SchoolTravel,trial.View,pack,transit,trial.Plaza,trial.AwaitingAwakening);
            if(trial.AvenueOpen)
            {
                companion.localPosition=new Vector3(1.36f,1.91f+.15f*Mathf.Sin(arrival*3),2.6f);
                companion.localScale=Vector3.one*.36f;
                companion.localRotation=Quaternion.Euler(0,0,12*Mathf.Sin(arrival*2));
            }
            previous=anchor;
            if(!opened || !trial.CurrentTrial.Complete) return;
            Debug.Log($"Journey exit bridgePeak={Peak:F3} playerY={feet.y:F3}");
            Shader.SetGlobalVector("_CampusBase",Vector4.zero);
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
            sky?.Storm.Dispose();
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
            if((State==Phase.Courtyard && trial.AwaitingAwakening) || State==Phase.Battle) reader.Paint();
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
                    Band(242,21,796,90);
                    string title,guide;
                    if(pack==null)
                    {
                        title=rift.Clear?"山海图谱    /    应龙苏醒":!rift.Started?"2124    /    中山大学二百年校庆    ·    神笔公测":$"山海图谱    /    金乌 {3*(rift.Wave-1)}/9";
                        guide=!rift.Started?"计算机学院 · 神笔开发组    /    为怀士堂公开课开一条路":"对准金乌或光塔，画出的轮廓会向前飞";
                    }
                    else
                    {
                        title=pack.Failed?"连接中断":pack.Cleared?"怀士堂公开课    /    步行路线中断":$"山海图谱    /    神兽 {pack.Alive}    气血 {pack.Life}    "+(pack.Guard>0?"护体":"");
                        guide=pack.Failed?"左键重试":pack.Cleared?"“同学，我没有翅膀。怎么去听课？”":$"应龙 {pack.Health[2]}/24    画圈命中可护体，避开红圈";
                    }
                    Text(26,title,24,gold);
                    Text(65,guide,19,paper);
                    Band(0,635,1280,85);
                    Text(641,pack?.Cleared==true?"穿过光环，沿灯列前往河岸，落地后画桥":reader.Multi?reader.Feedback:
                        pack==null?"按住右键画出任意形状，松开冲击金乌或光塔":"右键画冲击波    左键近战连击",20,gold);
                    Text(677,"WASD 移动    鼠标转头    空格上升    C 下降",17,paper);
                    if(pack!=null && pack.Impact>0) Band(0,0,1280,8);
                    if(!Automatic && !reader.Drawing && !reader.Multi)
                        GUI.DrawTexture(new Rect(638,358,4,4),Texture2D.whiteTexture);
                }
                else
                {
                    Band(330,26,620,91);
                    Text(34,"康乐园    /    "+(run.GateOpen?"怀士堂公开课":"步行路线验证"),24,gold);
                    Text(75,trial.Objective(),19,paper);
                    if(!crossing.Drawing && arrival<6) Text(124,"国家超级计算广州中心    ·    神笔模拟空间",18,gold);
                }
            }
            else if(State!=Phase.Battle && stateTime>.52f)
            {
                bool won=State==Phase.Cleared;
                Band(330,227,620,250);
                Text(248,won?"怀士堂开讲":"试炼未竟",38,gold);
                Text(318,won?"后排有人举手。“同学，门口那座桥是你画的吧？”":
                    battle.Fight.Second?"离开红圈，画闭环击中镇灵兽可以护体":"空格升起避开地震，右键画出冲击波",21,paper);
                Text(369,$"战斗 {battle.Steps/60f:F1} 秒     命中 {battle.Strikes} 次     受击 {battle.Wounds} 次     挑战 {Attempts} 次",18,gold);
                Text(418,won?"左键重新游历":"左键重试",19,paper);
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
                    Text(359,$"      自由笔迹 {InkTriangles} 面    塔体破损 {Fragments}/96",17,paper);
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
