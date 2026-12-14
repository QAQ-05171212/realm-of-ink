using UnityEngine;
using RealmOfInk.Shared;

namespace RealmOfInk.NPR
{
    public class InkTransitionTester : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour visualTarget;
        [SerializeField] private WorldKind fromWorld = WorldKind.Reality;
        [SerializeField] private WorldKind targetWorld = WorldKind.Ink;
        [SerializeField][Range(0f, 1f)] private float progress = 1f;
        [SerializeField] private Vector3 origin = Vector3.zero;
        [SerializeField] private bool autoSweep;
        [SerializeField] private float sweepSpeed = 0.5f;

        private IWorldVisual _visual;

        private void Awake()
        {
            _visual = visualTarget as IWorldVisual ?? GetComponent<IWorldVisual>();
        }

        private void Update()
        {
            if (autoSweep)
            {
                progress = Mathf.PingPong(Time.time * sweepSpeed, 1f);
            }

            if (_visual != null)
            {
                var transition = new WorldTransition
                {
                    From = fromWorld,
                    Target = targetWorld,
                    Progress = progress,
                    Origin = origin
                };
                _visual.SetTransition(transition);
            }
        }
    }
}