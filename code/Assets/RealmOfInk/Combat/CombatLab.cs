using System;
using System.Collections.Generic;
using RealmOfInk.Shared;
using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat
{
    public sealed partial class CombatLab : MonoBehaviour, ICombatEvents, IDebugModule
    {
        public CombatRig student, guardian;
        public Shader pigment;
        public Camera view;
        public string encounterId="kapok-court";
        public event Action<string> BossDefeated;
        public Encounter Fight { get; private set; }
        public string Id => "combat";
        public string DisplayName => "红棉试炼";
        public void SetVisible(bool visible) => debug=visible;
        public bool Playback { get; private set; }
        public bool Comparing { get; private set; }
        public InputMode Mode { get; set; }
        public int Steps { get; private set; }

        Studio art;
        Transform arena, lab, left, right, blade, bubble, vines;
        LineRenderer area, fill, playerDisc, bossDisc, melee;
        bool debug, paused, dragging, smoke;
        float yaw, pitch=19, timer, accumulator, damageTime, endTime;
        string damage="";
        Command pending;
        readonly List<Vector2> stroke=new();
        GameObject drawnSword, drawnShield;

        void Awake()
        {
            art=new Studio(pigment);
            arena=Joint(transform,"Combat");
            art.Court(arena);
            student.Build(art);
            guardian.Build(art);
            area=art.Circle(arena,Red,1,.085f);
            fill=art.Circle(arena,Gold,1,.052f);
            melee=art.Circle(arena,Gold,1,.06f);
            playerDisc=art.Circle(arena,Teal,Encounter.PlayerRadius,.04f);
            bossDisc=art.Circle(arena,Pale,Encounter.BossRadius,.04f);
            vines=Joint(arena,"Vines");
            for(int i=0;i<10;i++)
            {
                var pivot=Joint(vines,"Vine");
                pivot.localRotation=Quaternion.Euler(0,i*36,0);
                art.Part(pivot,Jade,0,.85f,1.45f,.28f,1.96f,.26f,6,.02f,0,-23);
            }
            blade=Joint(arena,"InkSword");
            art.Part(blade,Teal,0,0,.34f,.26f,1.47f,.14f,5,.01f,0,90);
            art.Part(blade,Gold,0,0,-.31f,.56f,.1f,.2f);
            bubble=Joint(arena,"Ward");
            for(int i=0;i<5;i++)
                art.Circle(bubble,Teal,1.24f,.042f).transform.localRotation=Quaternion.Euler(90,i*36,0);
            art.Circle(bubble,Gold,1.24f,.065f);
            lab=Joint(transform,"RotationLab");
            left=Pointer(-2.8f,Red);
            right=Pointer(2.8f,Jade);
            lab.gameObject.SetActive(false);
            smoke=Array.IndexOf(Environment.GetCommandLineArgs(),"-combatSmoke")>=0;
            if(smoke) Application.runInBackground=true;
            ResetTrial(smoke);
        }

        Transform Pointer(float x,string color)
        {
            var basePlate=Joint(lab,"Dial",x);
            art.Part(basePlate,Ink,0,-.11f,0,4.7f,.2f,4.7f,64);
            art.Circle(basePlate,Gold,2.14f,.025f);
            for(int i=0;i<36;i++)
            {
                var tick=Joint(basePlate,"Degree");
                tick.localRotation=Quaternion.Euler(0,10*i,0);
                art.Part(tick,i==1||i==35?Teal:Gold,0,.02f,1.92f,.042f,.04f,i%9==0?.35f:.16f);
            }
            var arrow=Joint(basePlate,"Rotation probe");
            art.Part(arrow,color,0,.18f,.55f,.23f,.22f,1.42f);
            art.Part(arrow,color,0,.18f,1.41f,.68f,.82f,.38f,4,.02f,0,90);
            art.Part(arrow,Pale,0,.27f,0,.34f,.24f,.34f,8);
            return arrow;
        }

        public void ResetTrial(bool playback)
        {
            if(Fight!=null)
            {
                Fight.BossDefeated-=Victory;
                Fight.Damaged-=Damage;
            }
            ClearDrawing();
            if(drawnSword) Destroy(drawnSword);
            if(drawnShield) Destroy(drawnShield);
            Fight=new Encounter(encounterId,Vector3.back*4,Vector3.forward*4);
            Fight.BossDefeated+=Victory;
            Fight.Damaged+=Damage;
            Steps=0;
            yaw=damageTime=endTime=accumulator=0;
            pitch=19;
            pending=default;
            Playback=playback;
            if(playback) debug=true;
            student.transform.localRotation=Quaternion.identity;
            guardian.transform.localRotation=Quaternion.Euler(0,180,0);
        }

        void Victory(string id)
        {
            Debug.Log("BossDefeated "+id+" step="+Steps);
            BossDefeated?.Invoke(id);
        }

        void Damage(bool enemy,float amount,Element element)
        {
            (enemy?guardian:student).Flash();
            damage=(enemy?"镇灵兽  −":"学子  −")+Mathf.RoundToInt(amount);
            damageTime=.52f;
        }

        public bool BindDrawing(DrawEntity entity)
        {
            if(!entity.Root || !Fight.Cast(entity.Kind)) return false;
            if(entity.Collider) entity.Collider.enabled=false;
            if(entity.Kind==DrawKind.Sword) drawnSword=entity.Root;
            else drawnShield=entity.Root;
            return true;
        }

        void ClearDrawing()
        {
            dragging=false;
            stroke.Clear();
            Mode=InputMode.Gameplay;
        }

        void DrawInput()
        {
            Vector2 p=Input.mousePosition;
            if(Input.GetMouseButtonDown(0)) { stroke.Clear(); dragging=true; }
            if(!dragging) return;
            if(stroke.Count==0 || Vector2.Distance(p,stroke[^1])>=4) stroke.Add(p);
            if(!Input.GetMouseButtonUp(0)) return;
            float length=0;
            for(int i=1;i<stroke.Count;i++) length+=Vector2.Distance(stroke[i-1],stroke[i]);
            if(length>=60)
            {
                float ratio=Vector2.Distance(stroke[0],stroke[^1])/length;
                if(ratio>.81f) Fight.Cast(DrawKind.Sword);
                else if(ratio<.19f) Fight.Cast(DrawKind.Shield);
            }
            ClearDrawing();
        }

        public void Compare(bool enabled)
        {
            Comparing=enabled;
            timer=0;
            paused=false;
            ClearDrawing();
            pending=default;
            arena.gameObject.SetActive(!enabled);
            student.gameObject.SetActive(!enabled);
            guardian.gameObject.SetActive(!enabled);
            if(drawnSword) drawnSword.SetActive(!enabled);
            if(drawnShield) drawnShield.SetActive(!enabled);
            lab.gameObject.SetActive(enabled);
            view.orthographic=enabled;
        }

        Command Demo()
        {
            var f=Fight;
            Vector3 dir=f.Boss-f.Player;
            f.Affinity=f.Second?Element.Fire:Element.Wood;
            bool attack=dir.magnitude<2.85f && f.State!=Beast.Transform;
            bool dodge=f.State==Beast.Warn && f.Clock>f.Warning-.18f && f.Ward<=0;
            return new Command
            {
                Direction=dodge?-dir.normalized:dir.magnitude>2.8f?dir.normalized:Vector3.zero,
                Light=attack && !dodge && Steps%37<8,
                Charge=attack && Steps>145 && Steps<202,
                Dodge=dodge, Sword=Steps==22 || (f.Second && f.State==Beast.Recover),
                Shield=f.State==Beast.Warn && !f.Second && Steps<200
            };
        }

        void Update()
        {
            if(Mode==InputMode.Menu) return;
            if(Input.GetKeyDown(KeyCode.V)) Compare(!Comparing);
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(Comparing) Compare(false);
                else if(Mode==InputMode.Drawing) ClearDrawing();
#if UNITY_STANDALONE && !UNITY_EDITOR
                else Application.Quit();
#endif
            }
            if(Comparing)
            {
                if(Input.GetKeyDown(KeyCode.Space)) paused=!paused;
                if(!paused) timer+=Time.deltaTime*.4f;
                if(Input.GetKeyDown(KeyCode.M)) { paused=true; timer=.5f; }
                float u=Mathf.PingPong(timer,1);
                left.localRotation=Rotation.Sample(u,false);
                right.localRotation=Rotation.Sample(u,true);
                view.orthographicSize=Mathf.Max(4.1f,5.7f/view.aspect);
                PlaceCamera(Vector3.up*10,Quaternion.Euler(90,0,0));
                return;
            }
            if(Input.GetKeyDown(KeyCode.T)) ResetTrial(false);
            if(Input.GetKeyDown(KeyCode.B)) ResetTrial(true);
            if(Input.GetKeyDown(KeyCode.C)) debug=!debug;
            var f=Fight;
            if(!Playback && !f.Finished)
            {
                if(Input.GetKeyDown(KeyCode.E))
                {
                    if(Mode==InputMode.Drawing) ClearDrawing();
                    else { Mode=InputMode.Drawing; pending=default; }
                }
                if(Mode==InputMode.Drawing) DrawInput();
                else
                {
                    if(Input.GetKeyDown(KeyCode.Q)) f.Locked=!f.Locked;
                    for(int i=0;i<5;i++)
                        if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) f.Affinity=(Element)i;
                    if(!f.Locked && Input.GetMouseButton(1))
                    {
                        yaw+=Input.GetAxisRaw("Mouse X")*3;
                        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,10,53);
                    }
                    pending.Direction=Quaternion.Euler(0,yaw,0)*new Vector3(
                        Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
                    pending.Light|=Input.GetMouseButtonDown(0);
                    pending.Dodge|=Input.GetKeyDown(KeyCode.Space);
                    pending.Charge=Input.GetKey(KeyCode.F);
                    pending.Sword|=Input.GetKeyDown(KeyCode.Z);
                    pending.Shield|=Input.GetKeyDown(KeyCode.X);
                }
            }
            accumulator+=Mathf.Min(.12f,Time.deltaTime);
            while(accumulator>=Encounter.Step && !f.Finished)
            {
                f.Tick(Playback?Demo():pending);
                pending.Light=pending.Dodge=pending.Sword=pending.Shield=false;
                Steps++;
                accumulator-=Encounter.Step;
            }
            if(f.Finished)
            {
                endTime+=Time.deltaTime;
                ClearDrawing();
                if(smoke && endTime>=1) Application.Quit(f.State==Beast.Dead?0:1);
            }
            damageTime-=Time.deltaTime;
            student.Animate(f,Time.deltaTime);
            guardian.Animate(f,Time.deltaTime);
            if(f.Locked) yaw=Quaternion.LookRotation(f.Boss-f.Player).eulerAngles.y;
            // Offset the locked camera so the player does not hide the telegraph or the boss.
            Quaternion q=Quaternion.Euler(f.Locked?25:pitch,f.Locked?yaw-32:yaw,0);
            Vector3 pivot=f.Player+Vector3.up*1.32f;
            if(f.Locked) pivot+=(f.Boss-f.Player).normalized*.87f;
            PlaceCamera(pivot+q*Vector3.back*6.95f,q);
            Effects(f);
        }

        void PlaceCamera(Vector3 local,Quaternion rotation)
        {
            view.transform.SetPositionAndRotation(transform.TransformPoint(local),transform.rotation*rotation);
        }

        static void Show(Transform t,bool visible,Vector3 p)
        {
            t.gameObject.SetActive(visible);
            if(visible) t.localPosition=p;
        }

        void Effects(Encounter f)
        {
            Vector3 up=Vector3.up;
            bool warn=f.State==Beast.Warn, strike=f.State==Beast.Strike;
            Show(area.transform,warn||strike,f.Target+up*.075f);
            area.transform.localScale=Vector3.one*f.Radius;
            area.sharedMaterial=art.ColorOf(strike?Pale:Red);
            Show(fill.transform,warn||strike,f.Target+up*.09f);
            fill.transform.localScale=Vector3.one*f.Radius*(warn?f.Clock/f.Warning:1);
            Show(vines,f.Second && strike,f.Target);
            Show(playerDisc.transform,debug,f.Player+up*.12f);
            Show(bossDisc.transform,debug,f.Boss+up*.13f);
            Show(melee.transform,debug && f.Swing,f.StrikePoint+up*.16f);
            melee.transform.localScale=Vector3.one*f.Reach;
            melee.sharedMaterial=art.ColorOf(f.Active?Teal:Gold);
            Show(bubble,!drawnShield && f.Ward>0,f.Player+up);
            Show(blade,!drawnSword && f.Flight>0,f.Sword+up);
            if(f.Flight>0) blade.localRotation=Quaternion.LookRotation(f.SwordHeading);
            if(drawnSword)
            {
                drawnSword.transform.SetPositionAndRotation(transform.TransformPoint(f.Sword+up),transform.rotation*blade.localRotation);
                if(f.Flight<=0) Destroy(drawnSword);
            }
            if(drawnShield)
            {
                drawnShield.transform.position=transform.TransformPoint(f.Player+up);
                if(f.Ward<=0) Destroy(drawnShield);
            }
        }

        void OnDestroy()
        {
            if(drawnSword) Destroy(drawnSword);
            if(drawnShield) Destroy(drawnShield);
            if(font) Destroy(font);
            art?.Dispose();
        }
    }
}
