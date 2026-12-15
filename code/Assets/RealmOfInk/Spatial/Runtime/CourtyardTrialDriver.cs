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
        private static readonly Rect Hud = new Rect(16, 16, 435, 164);
        [SerializeField] private Transform playerStub;
        [SerializeField] private GameObject gateStub;
        [SerializeField] private Renderer sealStub;
        [SerializeField] private OrbitCamera rig;
        [SerializeField] private SpacePickerComponent picker;
        [SerializeField] private MonoBehaviour worldVisual;
        private CourtyardFlow run;
        private MaterialPropertyBlock sealProperties;
        private Camera trialCamera;
        private Color garden;

        // Optional host (e.g. CombatJourney) can observe the current trial and supply its own HUD.
        public CourtyardFlow CurrentTrial => run;
        public Transform PlayerAnchor => playerStub;
        public bool ShowHud { get; set; } = true;

        public event Action<WorldKind> WorldChanged;
        public event Action<string> GateOpened;
        public WorldKind ActiveWorld { get { return run == null ? WorldKind.Reality : Convert(run.ActiveWorld); } }

        public void Configure(Transform player, GameObject gate, Renderer seal, OrbitCamera orbit, SpacePickerComponent space)
        {
            playerStub = player;
            gateStub = gate;
            sealStub = seal;
            rig = orbit;
            picker = space;
        }

        private void Start()
        {
            if (playerStub == null || gateStub == null || sealStub == null || rig == null || picker == null)
            {
                Debug.LogError("CourtyardTrial requires the references from ProjectBootstrap.");
                enabled = false;
                return;
            }
            trialCamera = picker.ViewCamera;
            garden = trialCamera.backgroundColor;
            sealProperties = new MaterialPropertyBlock();
            ResetTrial();
            Debug.Log("Realm of Ink: MainGame ready.");
        }

        private void ResetTrial()
        {
            run = new CourtyardFlow();
            run.WorldChanged += world => WorldChanged?.Invoke(Convert(world));
            run.GateOpened += () => GateOpened?.Invoke("courtyard-gate");
            picker.SetPlane(Vector3.zero, Vector3.up);
            ApplyState();
            rig.Bind(playerStub);
        }

        private void Update()
        {
            if (!run.Complete) rig.ReadInput();
            if (Input.GetKeyDown(KeyCode.E)) run.TryActivate(CourtyardFlow.Seal);
            Vector2 pixel = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)
                && !Hud.Contains(new Vector2(pixel.x, Screen.height - pixel.y))
                && picker.TryDrawPoint(pixel, out Vector3 hit))
                run.TryActivate(new N.Vector2(hit.x, hit.z));
            if (Input.GetKeyDown(KeyCode.R)) run.TrySwitch();

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            Vector3 worldDirection = rig.Forward * vertical + Vector3.Cross(Vector3.up, rig.Forward) * horizontal;
            if (worldDirection.sqrMagnitude > 1) worldDirection.Normalize();
            worldDirection *= 3.9f * Mathf.Min(Time.deltaTime, 0.06f);
            run.Move(new N.Vector2(worldDirection.x, worldDirection.z));
            bool updateVisual = run.Transitioning;
            run.Tick(Time.deltaTime);
            if (updateVisual && worldVisual is IWorldVisual visual)
            {
                visual.SetTransition(new WorldTransition
                {
                    From = Convert(run.From),
                    Target = Convert(run.Target),
                    Progress = run.Progress,
                    Origin = new Vector3(run.TransitionOrigin.X, 0, run.TransitionOrigin.Y)
                });
            }
            ApplyState();
        }

        private void ApplyState()
        {
            playerStub.position = new Vector3(run.Position.X, 0.9f, run.Position.Y);
            gateStub.SetActive(!run.GateOpen);
            sealStub.GetPropertyBlock(sealProperties);
            sealProperties.SetColor("_BaseColor", run.SealActive ? new Color(0.21f, 0.53f, 0.44f) : new Color(0.94f, 0.69f, 0.31f));
            sealStub.SetPropertyBlock(sealProperties);
            float blend = run.Transitioning
                ? (run.Target == CourtyardWorld.Ink ? run.Progress : 1 - run.Progress)
                : (run.ActiveWorld == CourtyardWorld.Ink ? 1 : 0);
            trialCamera.backgroundColor = Color.Lerp(garden, new Color(0.38f, 0.51f, 0.52f), blend);
        }

        private void OnGUI()
        {
            if (run == null || !ShowHud) return;
            GUILayout.BeginArea(Hud, GUI.skin.box);
            GUILayout.Label("Realm of Ink | Courtyard trial");
            if (run.Complete) GUILayout.Label("Courtyard cleared.");
            else if (run.Transitioning) GUILayout.Label("Changing world");
            else if (!run.SealActive) GUILayout.Label("Approach the marker, then click it or press E.");
            else if (!run.GateOpen) GUILayout.Label("Press R to open the route in Ink.");
            else GUILayout.Label("Cross the gate and reach the exit.");
            GUILayout.Label("WASD / arrows: move   Right drag: orbit   Wheel: zoom");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Restart")) ResetTrial();
            if (GUILayout.Button("SpaceLab")) SceneManager.LoadScene("SpaceLab");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static WorldKind Convert(CourtyardWorld world)
        {
            return world == CourtyardWorld.Ink ? WorldKind.Ink : WorldKind.Reality;
        }
    }
}
