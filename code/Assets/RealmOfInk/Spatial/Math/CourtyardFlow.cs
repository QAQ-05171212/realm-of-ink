using System;
using System.Numerics;

namespace RealmOfInk.Space
{
    public enum CourtyardWorld { Reality, Ink }

    public sealed class CourtyardFlow
    {
        public const float GateZ = 2.8f;
        public const float FinishZ = 7.15f;
        public const float SwitchSeconds = 0.72f;
        public static readonly Vector2 Spawn = new Vector2(0, -6.15f);
        public static readonly Vector2 Seal = new Vector2(0, -1.5f);
        private const float GateHalfThickness = 0.52f;
        private bool reportedGate;

        public Vector2 Position { get; private set; } = Spawn;
        public Vector2 TransitionOrigin { get; private set; }
        public bool SealActive { get; private set; }
        public bool Complete { get; private set; }
        public bool Transitioning { get; private set; }
        public float Progress { get; private set; }
        public CourtyardWorld ActiveWorld { get; private set; }
        public CourtyardWorld From { get; private set; }
        public CourtyardWorld Target { get; private set; }
        public bool GateOpen { get { return SealActive && ActiveWorld == CourtyardWorld.Ink; } }
        public bool NearSeal { get { return Vector2.DistanceSquared(Position, Seal) <= 2.05f * 2.05f; } }
        public Func<float, float, bool> HasFooting { get; set; }
        public event Action<CourtyardWorld> WorldChanged;
        public event Action GateOpened;

        public bool TryActivate(Vector2 hit)
        {
            if (Complete || Transitioning || SealActive || !NearSeal) return false;
            if (!SpaceMath.Finite(hit.X) || !SpaceMath.Finite(hit.Y) || Vector2.DistanceSquared(hit, Seal) > 0.92f * 0.92f)
                return false;
            SealActive = true;
            return true;
        }

        public bool TrySwitch()
        {
            if (!SealActive || Complete || Transitioning) return false;
            if (ActiveWorld == CourtyardWorld.Ink && InGate(Position.Y)) return false;
            From = ActiveWorld;
            Target = ActiveWorld == CourtyardWorld.Reality ? CourtyardWorld.Ink : CourtyardWorld.Reality;
            TransitionOrigin = Position;
            Progress = 0;
            Transitioning = true;
            return true;
        }

        public void Tick(float seconds)
        {
            if (!Transitioning || !SpaceMath.Finite(seconds) || seconds <= 0) return;
            float before = Progress;
            Progress = Math.Min(1f, Progress + seconds / SwitchSeconds);
            if (before < 0.5f && Progress >= 0.5f)
            {
                ActiveWorld = Target;
                if (GateOpen && !reportedGate)
                {
                    reportedGate = true;
                    GateOpened?.Invoke();
                }
            }
            if (Progress >= 1)
            {
                Transitioning = false;
                WorldChanged?.Invoke(ActiveWorld);
            }
        }

        public void Move(Vector2 displacement)
        {
            if (Complete || Transitioning || !SpaceMath.Finite(displacement.X) || !SpaceMath.Finite(displacement.Y)) return;
            float length = displacement.Length();
            if (!SpaceMath.Finite(length)) return;
            Vector2 delta = displacement;
            if (length > 32f) delta *= 32f / length;
            int steps = Math.Max(1, (int)Math.Ceiling(delta.Length() / 0.15f));
            delta /= steps;
            for (int i = 0; i < steps; i++)
            {
                var stepX = new Vector2(Position.X + delta.X, Position.Y);
                if (CanOccupy(stepX)) Position = stepX;
                var stepZ = new Vector2(Position.X, Position.Y + delta.Y);
                if (CanOccupy(stepZ)) Position = stepZ;
                if (GateOpen && Position.Y >= FinishZ && Math.Abs(Position.X) <= 1.5f)
                {
                    Complete = true;
                    return;
                }
            }
        }

        private bool CanOccupy(Vector2 point)
        {
            if (Math.Abs(point.X) > 4.15f || point.Y < -7.3f || point.Y > 8.3f) return false;
            if (HasFooting != null && !HasFooting(point.X, point.Y)) return false;
            return !InGate(point.Y) || (GateOpen && Math.Abs(point.X) <= 1.35f);
        }

        private static bool InGate(float z)
        {
            return Math.Abs(z - GateZ) <= GateHalfThickness;
        }
    }
}
