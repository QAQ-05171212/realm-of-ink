using System;
using System.Collections.Generic;
using System.Numerics;
using RealmOfInk.Space;

namespace RealmOfInk.Tests
{
    public static class CourtyardCases
    {
        public static IEnumerable<KeyValuePair<string, Action>> All()
        {
            yield return Test("courtyard_seal_requires_reach_and_hit", () =>
            {
                var run = new CourtyardFlow();
                SpaceCases.True(!run.TryActivate(CourtyardFlow.Seal));
                Approach(run);
                SpaceCases.True(!run.TryActivate(new Vector2(2, -2)));
                SpaceCases.True(!run.TryActivate(new Vector2(float.NaN, -2)));
                SpaceCases.True(run.TryActivate(CourtyardFlow.Seal));
                SpaceCases.True(!run.TryActivate(CourtyardFlow.Seal));
            });
            yield return Test("courtyard_closed_gate_blocks_large_movement", () =>
            {
                var run = new CourtyardFlow();
                run.Move(new Vector2(0, 40));
                SpaceCases.True(run.Position.Y < CourtyardFlow.GateZ - 0.5f);
                SpaceCases.True(!run.Complete);
            });
            yield return Test("courtyard_switch_commits_geometry_at_midpoint", () =>
            {
                var run = Activated();
                int changes = 0, gates = 0;
                run.WorldChanged += _ => ++changes;
                run.GateOpened += () => ++gates;
                SpaceCases.True(run.TrySwitch());
                SpaceCases.True(!run.TrySwitch());
                Vector2 before = run.Position;
                run.Move(new Vector2(0, 1));
                SpaceCases.Near(run.Position, before);
                run.Tick(CourtyardFlow.SwitchSeconds * 0.49f);
                SpaceCases.True(!run.GateOpen && gates == 0);
                run.Tick(CourtyardFlow.SwitchSeconds * 0.02f);
                SpaceCases.True(run.GateOpen && gates == 1 && changes == 0);
                run.Tick(1);
                SpaceCases.True(!run.Transitioning && changes == 1 && gates == 1);
            });
            yield return Test("courtyard_rejects_closing_gate_on_player", () =>
            {
                var run = Activated();
                run.TrySwitch();
                run.Tick(1);
                run.Move(new Vector2(0, CourtyardFlow.GateZ - run.Position.Y));
                SpaceCases.True(!run.TrySwitch());
                SpaceCases.True(run.GateOpen);
            });
            yield return Test("courtyard_allows_reverse_transition_before_gate", () =>
            {
                var run = Activated();
                run.TrySwitch();
                run.Tick(1);
                SpaceCases.True(run.TrySwitch());
                run.Tick(1);
                SpaceCases.True(!run.GateOpen && run.ActiveWorld == CourtyardWorld.Reality);
            });
            yield return Test("courtyard_integration_reaches_exit_and_restarts", () =>
            {
                var run = Activated();
                run.TrySwitch();
                run.Tick(1);
                run.Move(new Vector2(0, 15));
                SpaceCases.True(run.Complete && run.Position.Y >= CourtyardFlow.FinishZ);
                var restarted = new CourtyardFlow();
                SpaceCases.True(!restarted.Complete && !restarted.SealActive && !restarted.GateOpen);
                SpaceCases.Near(restarted.Position, CourtyardFlow.Spawn);
            });
        }

        private static KeyValuePair<string, Action> Test(string name, Action action)
        {
            return new KeyValuePair<string, Action>(name, action);
        }

        private static void Approach(CourtyardFlow run)
        {
            run.Move(new Vector2(0, 3.6f));
        }

        private static CourtyardFlow Activated()
        {
            var run = new CourtyardFlow();
            Approach(run);
            SpaceCases.True(run.TryActivate(CourtyardFlow.Seal));
            return run;
        }
    }
}
