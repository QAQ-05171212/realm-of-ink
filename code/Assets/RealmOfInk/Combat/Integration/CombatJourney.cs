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
        SkyRift rift;
        SkyRiftView sky;
        SketchLandscape landscape;
        bool showGraph, pencil;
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
            smoke=Array.IndexOf(args,"-journeySmoke")>=0;
            Automatic=smoke || Array.IndexOf(args,"-journeyDemo")>=0;
            if(Automatic) Application.runInBackground=true;
            art=new Studio(battle.pigment);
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
            walker=Instantiate(battle.student);
            walker.gameObject.SetActive(true);
            SceneManager.MoveGameObjectToScene(walker.gameObject,courtyard);
            walker.Build(art);
            rift=new SkyRift();
            sky=new SkyRiftView(art,walker.transform);
            landscape=new SketchLandscape(art,courtyard);
            crossing.StrokeAccepted+=landscape.Rebuild;
            trial.AwaitingAwakening=true;
            Change(Phase.Courtyard);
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

        void Update()
        {
            stateTime+=Time.deltaTime;
            elapsed+=Time.unscaledDeltaTime;
            if(smoke && elapsed>85) { Fail("timeout"); return; }
            if(State==Phase.Loading) return;
            if(Input.GetKeyDown(KeyCode.G)) showGraph=!showGraph;
            if(Input.GetKeyDown(KeyCode.H))
            {
                pencil=!pencil;
                Shader.SetGlobalFloat("_KangyuanPencil",pencil?1:0);
            }
            if(State==Phase.Courtyard)
            {
                if(crossing.Drawing) return;
                if(Input.GetKeyDown(KeyCode.F8)) Automatic=true;
                var run=trial.CurrentTrial;
                bool autoCast=Automatic && stateTime>.65f;
                if(!rift.Clear || rift.Flash>0)
                {
                    if(rift.Advance(Mathf.Min(.1f,Time.deltaTime),autoCast || Input.GetKey(KeyCode.J),
                        autoCast || Input.GetKey(KeyCode.K),autoCast || Input.GetKey(KeyCode.L)) && rift.Clear)
                        Debug.Log("Journey awakening complete");
                    trial.AwaitingAwakening=!rift.Clear || rift.Flash>0;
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

        void LateUpdate()
        {
            if(State!=Phase.Courtyard || trial.CurrentTrial==null) return;
            Vector3 anchor=trial.PlayerAnchor.position;
            Vector3 feet=anchor-Vector3.up*.9f;
            Peak=Mathf.Max(Peak,feet.y);
            var delta=anchor-previous;
            delta.y=0;
            walker.Travel(feet,delta,stateTime,Time.deltaTime,Mathf.Clamp01(rift.Flash*5));
            sky.Render(rift,stateTime);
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
            if(trial) trial.GateOpened-=OnGate;
            if(battle)
            {
                battle.Started-=OnStarted;
                battle.BossDefeated-=OnDefeated;
                battle.DrawingAccepted-=OnDrawing;
            }
            art?.Dispose();
            if(font) Destroy(font);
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
                    Text(34,rift.Clear?"应龙降世    /    康园得守":$"康园守印人    /    天裂 {rift.Wave} · {rift.Broken}/6",25,gold);
                    Text(76,rift.Hint+(rift.Started && !rift.Clear ? $"    {rift.Window-rift.Age:F1} 秒" : ""),20,paper);
                    Band(0,657,1280,63);
                    Text(671,"中山大学计算机学院  ·  东校园图形学实验  /  康乐园天隙    G 算法    H 彩铅    F8 演示",19,paper);
                }
                else
                {
                Band(390,26,500,91);
                Text(34,"墨起康园    /    "+(run.GateOpen?"山海画境":"康园庭院"),24,gold);
                Text(75,trial.Objective(),19,paper);
                Band(0,657,1280,63);
                Text(671,Automatic?"自动演示    /    过桥、开门、红棉试炼":"WASD 移动   Shift 疾行   右拖环视   B 一笔成景   E 激活   R 入画   G 算法   H 彩铅   F8 演示",20,paper);
                }
            }
            else if(State!=Phase.Battle && stateTime>.52f)
            {
                bool won=State==Phase.Cleared;
                Band(330,227,620,250);
                Text(248,won?"万象归元":"试炼未竟",38,gold);
                Text(318,won?"红棉封印已修复，康园重归安宁":
                    battle.Fight.Second?"离开预警红圈，闪避藤蔓后用火系反击":"气血耗尽，闪避或结界可以抵挡地震",21,paper);
                Text(369,$"战斗 {battle.Steps/60f:F1} 秒     命中 {battle.Strikes} 次     受击 {battle.Wounds} 次     挑战 {Attempts} 次",18,gold);
                Text(418,"回车  重新游历       T  重试战斗       B  自动挑战",19,paper);
            }
            if(showGraph && crossing)
            {
                Band(18,287,415,202);
                style.alignment=TextAnchor.MiddleLeft;
                Text(294,"     中山大学计算机学院  ·  图形学实验",20,gold);
                Text(330,"      草图采样 "+crossing.Samples+" 点    →    近桥与远山",17,paper);
                Text(359,$"      桥面网格 {crossing.Vertices} 顶点   {crossing.Triangles} 三角形",17,paper);
                Text(388,"      H  彩铅分层    "+(pencil?"轮廓 + 明暗 + 排线":"原色"),17,paper);
                Text(421,"      研究启发    高成英等（第一作者）",16,gold);
                Text(447,"      SketchyCOCO · CVPR 2020    PencilArt · 2018",16,paper);
                style.alignment=TextAnchor.MiddleCenter;
            }
            GUI.matrix=matrix;
        }
    }
}
