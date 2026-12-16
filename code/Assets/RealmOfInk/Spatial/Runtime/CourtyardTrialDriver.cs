using System;
using RealmOfInk.Shared;
using RealmOfInk.Space;
using UnityEngine;
using UnityEngine.SceneManagement;
using N = System.Numerics;

namespace RealmOfInk.Spatial
{
    public sealed class CourtyardTrialDriver : MonoBehaviour, IWorldEvents, ILevelEvents
    {
        private static Rect Hud => new Rect(10, 10, Mathf.Min(350, Screen.width - 20), 66);
        private Font font;
        private GUIStyle label;
        private GUIStyle button;
        [SerializeField] private Transform playerStub;
        [SerializeField] private GameObject gateStub;
        [SerializeField] private Renderer sealStub;
        [SerializeField] private OrbitCamera rig;
        [SerializeField] private SpacePickerComponent picker;
        [SerializeField] private MonoBehaviour worldVisual;
        private CourtyardBridge bridge;
        private CourtyardFlow run;
        private MaterialPropertyBlock sealProperties;
        private Camera trialCamera;
        private Color garden;
        private CameraClearFlags originalClear;
        public Camera View => trialCamera;
        private Vector3 schoolOrigin;
        static readonly Quaternion East=Quaternion.Euler(0,90,0);
        const float AvenueLength=22;
        public Vector3 Plaza=>schoolOrigin-Vector3.up*.9f;
        public Vector3 SchoolTravel=>Quaternion.Inverse(East)*(playerStub.position-schoolOrigin);
        public bool AvenueOpen { get; private set; }
        public bool DemoFlight { get; set; }
        public bool FreeSketch { get; set; }
        public float Altitude { get; private set; }
        public bool Flying { get; private set; }
        float heightTarget;
        public void ToggleFlight()
        {
            if(!AwaitingAwakening) return;
            Flying=!Flying;
            heightTarget=Flying?3:0;
        }
        public void OpenAvenue()
        {
            if(AvenueOpen) return;
            AvenueOpen=true;
            rig.FaceAvenue();
        }
        private bool wasTransitioning;
        private WorldKind lastReportedWorld;

        // Optional host (e.g. CombatJourney) can observe the current trial and supply its own HUD.
        public CourtyardFlow CurrentTrial => run;
        public Transform PlayerAnchor => playerStub;
        public void SetFirstPerson(bool active) => rig.SetFirstPerson(active);
        public bool AwaitingAwakening
        {
            get => rig && rig.SchoolView;
            set
            {
                if (rig.SchoolView == value) return;
                rig.SchoolView = value;
                if(value) rig.FaceSchool();
                if (trialCamera && run != null)
                {
                    ApplyState();
                    if(value) playerStub.position=schoolOrigin;
                }
            }
        }
        public bool ShowHud { get; set; } = true;

        public event Action<WorldKind> WorldChanged;
        public event Action<string> GateOpened;
        public WorldKind ActiveWorld { get { return run == null ? WorldKind.Reality : Convert(run.ActiveWorld); } }

        public void Configure(
            Transform player,
            GameObject gate,
            Renderer seal,
            OrbitCamera orbit,
            SpacePickerComponent space,
            MonoBehaviour visual = null)
        {
            playerStub = player;
            gateStub = gate;
            sealStub = seal;
            rig = orbit;
            picker = space;
            if (visual != null) worldVisual = visual;
        }

        private IWorldVisual ResolveWorldVisual()
        {
            if (worldVisual is IWorldVisual explicitVisual) return explicitVisual;
            return GetComponent<IWorldVisual>();
        }

        private void PushVisualTransition(WorldKind from, WorldKind target, float progress, Vector3 origin)
        {
            IWorldVisual visual = ResolveWorldVisual();
            if (visual == null) return;
            visual.SetTransition(new WorldTransition
            {
                From = from,
                Target = target,
                Progress = Mathf.Clamp01(progress),
                Origin = origin
            });
        }

        private void SyncSteadyWorldVisual(bool force = false)
        {
            if (run == null) return;
            WorldKind current = Convert(run.ActiveWorld);
            if (!force && current == lastReportedWorld) return;
            lastReportedWorld = current;
            WorldKind previous = current == WorldKind.Ink ? WorldKind.Reality : WorldKind.Ink;
            PushVisualTransition(previous, current, 1f, new Vector3(run.Position.X, 0f, run.Position.Y) * campusScale);
        }

        // Flow coordinates remain in original courtyard units, including automated input.
        private float campusScale = 1f;

        private void ApplyCampusScale()
        {
            if (gameObject.scene.path != "Assets/RealmOfInk/Scenes/MainGame.unity") return;

            campusScale = 2.5f;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                switch (root.name)
                {
                    case "Courtyard":
                    case "Ground":
                    case "WallStub":
                    case "GateFrameStub":
                    case "GateLintelStub":
                    case "GateStub":
                    case "SealStub":
                    case "ExitStub":
                        root.transform.position *= campusScale;
                        root.transform.localScale *= campusScale;
                        break;
                }
            }
            // River, ripples and rings are local children of the trial object.
            transform.localScale *= campusScale;
            Physics.SyncTransforms();
        }

        private void Start()
        {
            if (playerStub == null || gateStub == null || sealStub == null || rig == null || picker == null)
            {
                Debug.LogError("CourtyardTrial requires the references from ProjectBootstrap.");
                enabled = false;
                return;
            }
            bridge = GetComponent<CourtyardBridge>();
            if (bridge)
            {
                ApplyCampusScale();
                bridge.Initialize(rig, picker, campusScale);
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    if (root.name == "Courtyard") CourtyardBridge.ApplyInkLayer(root);
            }
            trialCamera = picker.ViewCamera;
            garden = trialCamera.backgroundColor;
            originalClear = trialCamera.clearFlags;
            sealProperties = new MaterialPropertyBlock();
            ResetTrial();
            Debug.Log("Realm of Ink: MainGame ready.");
        }

        private void ResetTrial()
        {
            if (bridge) bridge.ClearBridge();
            run = new CourtyardFlow();
            if (bridge) run.HasFooting = bridge.HasFooting;
            run.WorldChanged += world => WorldChanged?.Invoke(Convert(world));
            run.GateOpened += () => GateOpened?.Invoke("courtyard-gate");
            picker.SetPlane(Vector3.zero, Vector3.up);
            wasTransitioning = false;
            lastReportedWorld = Convert(run.ActiveWorld);
            ApplyState();
            SyncSteadyWorldVisual(force: true);
            schoolOrigin = playerStub.position-Vector3.forward*AvenueLength;
            if(AwaitingAwakening) playerStub.position=schoolOrigin;
            rig.Bind(playerStub);
        }

        private void Update()
        {
            if (AwaitingAwakening)
            {
                if(!FreeSketch && !DemoFlight && !Input.GetMouseButton(1) && !Input.GetMouseButtonUp(1)) rig.ReadInput();
                float dt=Mathf.Min(Time.deltaTime,.06f);
                if(!DemoFlight)
                {
                    float lift=(Input.GetKey(KeyCode.Space)?1:0)-(Input.GetKey(KeyCode.C)?1:0);
                    heightTarget=Mathf.Clamp(heightTarget+dt*lift*5,0,7.5f);
                    Flying=heightTarget>0;
                }
                Vector3 heading=rig.Forward;
                var move=heading*Input.GetAxisRaw("Vertical")+Vector3.Cross(Vector3.up,heading)*Input.GetAxisRaw("Horizontal");
                if(DemoFlight) move=AvenueOpen?Vector3.forward:Vector3.zero;
                float speed=(Flying?7:4)*(Input.GetKey(KeyCode.LeftShift)?1.48f:1);
                var offset=playerStub.position-schoolOrigin+Vector3.ClampMagnitude(move,1)*speed*dt;
                offset.x=Mathf.Clamp(offset.x,-5,3);
                offset.z=Mathf.Clamp(offset.z,-5,AvenueOpen?AvenueLength:5);
                float ceiling=AvenueOpen?Mathf.Clamp((AvenueLength-offset.z)*.65f,0,7.5f):7.5f;
                Altitude=Mathf.MoveTowards(Altitude,Mathf.Min(heightTarget,ceiling),dt*6.5f);
                offset.y=Altitude;
                playerStub.position=schoolOrigin+offset;
                if(AvenueOpen && offset.z>=AvenueLength && Altitude<=.001f)
                {
                    run.Move(new N.Vector2(offset.x/campusScale,0));
                    Flying=false;
                    AwaitingAwakening=false;
                    rig.SetFirstPerson(rig.FirstPerson);
                }
                return;
            }
            if (bridge && bridge.Drawing)
            {
                bridge.ReadStroke(new Rect(10, 10, Hud.width, 32));
                if (!bridge.Drawing)
                {
                    sealStub.enabled = true;
                    ApplyState();
                }
                return;
            }
            if (bridge && !run.Complete && !run.Transitioning && !CourtyardBridge.OverWater(run.Position.Y) && (ShowHud?Input.GetKeyDown(KeyCode.B):Input.GetMouseButtonDown(1)))
            {
                sealStub.enabled = false;
                bridge.Begin(!ShowHud);
                return;
            }
            if (!sealStub.enabled) sealStub.enabled = true;
            if (!run.Complete) rig.ReadInput();
            bool reachedBank = !bridge || run.Position.Y >= CourtyardBridge.FarBank + 0.2f;
            if (!ShowHud && reachedBank && Input.GetMouseButtonDown(0)) Interact();
            if (ShowHud && reachedBank && Input.GetKeyDown(KeyCode.E)) run.TryActivate(CourtyardFlow.Seal);
            Vector2 pixel = Input.mousePosition;
            if (ShowHud && reachedBank && Input.GetMouseButtonDown(0)
                && !Hud.Contains(new Vector2(pixel.x, Screen.height - pixel.y))
                && picker.TryDrawPoint(pixel, out Vector3 hit))
                run.TryActivate(new N.Vector2(hit.x, hit.z) / campusScale);
            if (ShowHud && Input.GetKeyDown(KeyCode.R)) run.TrySwitch();

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            Vector3 worldDirection = rig.Forward * vertical + Vector3.Cross(Vector3.up, rig.Forward) * horizontal;
            if (worldDirection.sqrMagnitude > 1) worldDirection.Normalize();
            worldDirection *= (Input.GetKey(KeyCode.LeftShift) ? 8f : 3.9f) * Mathf.Min(Time.deltaTime, 0.06f);
            run.Move(new N.Vector2(worldDirection.x, worldDirection.z) / campusScale);
            bool updateVisual = run.Transitioning;
            run.Tick(Time.deltaTime);

            Vector3 origin = new Vector3(run.TransitionOrigin.X, 0f, run.TransitionOrigin.Y) * campusScale;
            if (updateVisual)
            {
                PushVisualTransition(Convert(run.From), Convert(run.Target), run.Progress, origin);
            }
            else if (wasTransitioning)
            {
                // 过渡刚结束时补齐最终进度 1，确保材质停在目标世界状态
                PushVisualTransition(Convert(run.From), Convert(run.Target), 1f, origin);
                lastReportedWorld = Convert(run.ActiveWorld);
            }
            else
            {
                SyncSteadyWorldVisual();
            }
            wasTransitioning = run.Transitioning;

            ApplyState();
        }

        public bool Interact()
        {
            if(run.GateOpen || !run.NearSeal || (bridge && run.Position.Y<CourtyardBridge.FarBank+.2f)) return false;
            if(!run.SealActive && !run.TryActivate(CourtyardFlow.Seal)) return false;
            return run.TrySwitch();
        }

        private void ApplyState()
        {
            float surface = bridge ? bridge.Surface(run.Position.X, run.Position.Y) : 0f;
            playerStub.position = new Vector3(run.Position.X * campusScale, surface + 0.9f, run.Position.Y * campusScale);
            gateStub.SetActive(!run.GateOpen);
            sealStub.GetPropertyBlock(sealProperties);
            sealProperties.SetColor("_BaseColor", run.SealActive ? new Color(0.21f, 0.53f, 0.44f) : new Color(0.94f, 0.69f, 0.31f));
            sealStub.SetPropertyBlock(sealProperties);
            float blend = run.Transitioning
                ? (run.Target == CourtyardWorld.Ink ? run.Progress : 1 - run.Progress)
                : (run.ActiveWorld == CourtyardWorld.Ink ? 1 : 0);
            trialCamera.clearFlags = AwaitingAwakening ? CameraClearFlags.SolidColor : originalClear;
            trialCamera.backgroundColor = AwaitingAwakening ? new Color(.024f,.04f,.13f) : Color.Lerp(garden, new Color(0.38f, 0.51f, 0.52f), blend);
        }

        public string Objective()
        {
            if (run.Complete) return "庭院试炼完成！";
            if (run.Transitioning) return "正在切换画境…";
            if (bridge && bridge.Drawing) return bridge.Hint;
            if (bridge && CourtyardBridge.OverWater(run.Position.Y)) return "沿木桥过河，走到对岸后可重新绘制";
            if (bridge && !string.IsNullOrEmpty(bridge.Hint) && Time.time < bridge.HintUntil) return bridge.Hint;
            if(!ShowHud)
            {
                if(bridge && !bridge.Built) return "右键展开河面，再按住右键连接两岸金环";
                if(bridge && run.Position.Y<CourtyardBridge.NearBank) return "沿桥过河，右键可重画";
                if(!run.GateOpen) return run.NearSeal?"左键激活机关并开门":"走近金色机关";
                return "穿过院门，前往怀士堂";
            }
            if (bridge && !bridge.Built) return "按 B 俯视河面，画一座桥";
            if (bridge && run.Position.Y < CourtyardBridge.NearBank) return "沿桥过河  ·  B 重新绘桥";
            if (!run.SealActive) return "靠近金色机关，按 E 激活";
            if (!run.GateOpen) return "按 R 进入画境，打开院门";
            return "穿过院门，走到怀士堂前的终点";
        }

        private void OnGUI()
        {
            if (run == null || !ShowHud) return;
            if (label == null)
            {
                font = RealmOfInk.Shared.ChineseHudFont.Create(16);
                label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 14, alignment = TextAnchor.MiddleLeft };
                label.normal.textColor = Color.white;
                button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 12 };
            }
            bool drawing = bridge && bridge.Drawing;
            var rect = Hud;
            if (drawing) rect.height = 32;
            var color = GUI.color;
            GUI.color = new Color(0.035f, 0.11f, 0.13f, 0.88f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.Label(new Rect(18, 11, rect.width - 14, 30), Objective(), label);
            if (drawing) return;
            GUI.Label(new Rect(18, 40, 190, 28), "WASD 移动  ·  右拖转向", label);
            if (GUI.Button(new Rect(rect.xMax - 146, 42, 58, 25), "重开", button)) ResetTrial();
            if (GUI.Button(new Rect(rect.xMax - 84, 42, 76, 25), "空间实验室", button)) SceneManager.LoadScene("SpaceLab");
        }

        private void OnDisable()
        {
            // The battle shares the URP settings asset with the additive courtyard.
            if (run != null) PushVisualTransition(WorldKind.Ink, WorldKind.Reality, 1f, Vector3.zero);
        }

        private void OnDestroy()
        {
            if (font) Destroy(font);
        }

        private static WorldKind Convert(CourtyardWorld world)
        {
            return world == CourtyardWorld.Ink ? WorldKind.Ink : WorldKind.Reality;
        }
    }
}