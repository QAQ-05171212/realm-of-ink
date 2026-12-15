using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using RealmOfInk.Shared;
using System;

namespace RealmOfInk.Combat.Tests
{
    public sealed class CombatMeasurements
    {
        // Explicit samples allow the report to be regenerated from the Unity test log.
        [Test]
        public void RotationPath()
        {
            float euler=0, arc=0;
            for(int i=0;i<=60;i++)
            {
                float t=i/60f;
                float Travel(bool spherical) => i==0 ? 0 : Vector3.Angle(
                    Rotation.Sample((i-1)/60f,spherical)*Vector3.forward,
                    Rotation.Sample(t,spherical)*Vector3.forward);
                float de=Travel(false), dq=Travel(true);
                euler+=de;
                arc+=dq;
                Debug.Log(FormattableString.Invariant($"ROT,{i},{t:F6},{de:F6},{dq:F6},{euler:F6},{arc:F6}"));
                if(i==0) continue;
                Assert.That(de,Is.EqualTo(340f/60).Within(.002f));
                Assert.That(dq,Is.EqualTo(20f/60).Within(.002f));
            }
        }

        [Test]
        public void CollisionWindowAndThreshold()
        {
            // Test the exact geometric boundary separately from motion during wind-up.
            foreach(bool heavy in new[]{false,true})
            {
                foreach(float offset in new[]{-.01f,0,.01f})
                {
                    float radius=heavy?1.56f:1.06f;
                    float limit=radius+Encounter.BossRadius;
                    var center=Vector3.forward*(heavy?1.55f:1.25f);
                    bool overlaps=Encounter.Touch(center,radius,center+Vector3.right*(limit+offset),Encounter.BossRadius);
                    Debug.Log(FormattableString.Invariant($"EDGE,{(heavy?"heavy":"light")},{limit:F3},{offset:F3},{(overlaps?1:0)}"));
                    Assert.AreEqual(offset<=0,overlaps);
                }
                var e=new Encounter("experiment",Vector3.zero,Vector3.forward*2.6f);
                int hits=0;
                e.Damaged+=(enemy,_,__)=>{ if(enemy) hits++; };
                e.Tick(new Command{Charge=heavy,Light=!heavy});
                if(heavy) e.Tick(default);
                var active=new List<int>();
                for(int i=0;e.Swing && i<60;i++)
                {
                    if(e.Active) active.Add(i);
                    Debug.Log(FormattableString.Invariant($"FRAME,{(heavy?"heavy":"light")},{i},{e.Motion:F6},{(e.Active?1:0)},{hits},{e.Health:F4}"));
                    e.Tick(default);
                }
                Assert.AreEqual(heavy?19:8,active[0]);
                Assert.AreEqual(heavy?29:15,active[^1]);
                Assert.AreEqual(1,hits);
            }
        }

        [Test]
        public void DamageControls()
        {
            foreach(string response in new[]{"idle","dodge","ward"})
            {
                var e=new Encounter("experiment",Vector3.zero,Vector3.forward*2.6f);
                int incoming=0;
                e.Damaged+=(enemy,_,__)=>{ if(!enemy) incoming++; };
                for(int i=0;i<74;i++)
                    e.Tick(new Command{Dodge=response=="dodge" && i==61,Shield=response=="ward" && i==61});
                Debug.Log(FormattableString.Invariant($"DEFENSE,{response},{incoming},{e.HP:F1},{e.Energy:F2},{e.Ink:F2},{e.Action}"));
                Assert.AreEqual(response=="idle"?1:0,incoming);
                Assert.AreEqual(response=="idle"?76:100,e.HP);
            }
        }

        [Test]
        public void StaleCommandsCannotReviveBoss()
        {
            var e=new Encounter("kapok-court",Vector3.zero,Vector3.forward*2.55f);
            int wins=0;
            e.BossDefeated+=id=>{Assert.AreEqual(e.Id,id);wins++;};
            for(int i=0;i<1500;i++)
            {
                e.Affinity=e.Second?Element.Fire:Element.Wood;
                e.Tick(new Command{Light=true,Sword=true,Shield=e.State==Beast.Warn});
            }
            Assert.AreEqual(1,wins);
            Assert.AreEqual(Beast.Dead,e.State);
            Assert.AreEqual(0,e.Flight);
            Assert.AreEqual(0,e.Ward);
            Assert.False(e.Cast(DrawKind.Sword));
        }
    }
}
