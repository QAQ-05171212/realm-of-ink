using NUnit.Framework;
using UnityEngine;
using RealmOfInk.Shared;

namespace RealmOfInk.Combat.Tests
{
    public class CombatTests
    {
        static Encounter Start(float distance=2.5f) => new Encounter("kapok",Vector3.zero,Vector3.forward*distance);
        static void Advance(Encounter e,int frames,Command input=default)
        {
            for(int i=0;i<frames;i++) e.Tick(input);
        }

        [Test]
        public void SlerpShortestAndUnit()
        {
            var q=Quaternion.Euler(40,-33,68);
            var inverseSign=new Quaternion(-q.x,-q.y,-q.z,-q.w);
            Assert.Less(Quaternion.Angle(q,Rotation.ShortArc(q,inverseSign,.5f)),.06f);
            Assert.Less(Quaternion.Angle(Quaternion.identity,Rotation.Sample(.5f,true)),.06f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity,Rotation.Sample(.5f,false)),179);
            for(int i=0;i<=100;i++)
            {
                var a=Quaternion.Euler(i,30,-10);
                var b=Quaternion.Euler(-110,143,45-i);
                var r=Rotation.ShortArc(a,b,i*.01f);
                Assert.That(Quaternion.Dot(r,r),Is.EqualTo(1).Within(.00001f));
                Assert.Less(Quaternion.Angle(Quaternion.Slerp(a,b,i*.01f),r),.08f);
            }
        }

        [Test]
        public void SampleTravel()
        {
            foreach(bool arc in new[]{false,true})
            {
                float length=0,min=360,max=0;
                for(int i=1;i<=60;i++)
                {
                    float delta=Vector3.Angle(Rotation.Sample((i-1)/60f,arc)*Vector3.forward,
                        Rotation.Sample(i/60f,arc)*Vector3.forward);
                    length+=delta;
                    min=Mathf.Min(min,delta);
                    max=Mathf.Max(max,delta);
                }
                Debug.Log($"arc={arc} steps=60 total={length:F4} min={min:F4} max={max:F4}");
                Assert.That(length,Is.EqualTo(arc?20:340).Within(.1f));
            }
        }

        [Test]
        public void TangentAndSweep()
        {
            Assert.True(Encounter.Touch(Vector3.zero,1,Vector3.right*2,1));
            Assert.False(Encounter.Touch(Vector3.zero,1,Vector3.right*2.001f,1));
            Assert.True(Encounter.Sweep(Vector3.left*10,Vector3.right*10,.1f,Vector3.zero,1));
            Assert.False(Encounter.Sweep(Vector3.zero,Vector3.zero,.1f,Vector3.right*2,1));
        }

        [Test]
        public void OneHitAndRecovery()
        {
            var e=Start();
            int hits=0;
            e.Damaged+=(boss,_,__)=>{if(boss) hits++;};
            e.Tick(new Command{Light=true});
            Advance(e,7);
            Assert.AreEqual(Encounter.MaxBoss,e.Health);
            e.Tick(default);
            Assert.AreEqual(1,hits);
            Advance(e,23);
            Assert.AreEqual(1,hits);
            Assert.AreEqual(Move.Idle,e.Action);
        }

        [Test]
        public void ChargeCostsEnergyAndDealsMore()
        {
            var e=Start();
            Advance(e,35,new Command{Charge=true});
            e.Tick(default);
            Assert.AreEqual(70,e.Energy);
            Advance(e,22);
            Assert.Less(e.Health,Encounter.MaxBoss-38);
        }

        [Test]
        public void HitDodgeAndShield()
        {
            foreach(int mode in new[]{0,1,2})
            {
                var e=Start();
                Advance(e,61);
                Assert.AreEqual(Beast.Warn,e.State);
                e.Tick(new Command{Dodge=mode==1,Shield=mode==2});
                Advance(e,10);
                Assert.AreEqual(mode==0?76:100,e.HP);
                if(mode==2) Assert.AreEqual(0,e.Ward);
                if(mode==1) Assert.Less(e.Energy,80);
            }
        }

        [Test]
        public void FlightKeepsCastElement()
        {
            var e=Start(8);
            Assert.True(e.Cast(DrawKind.Sword));
            Assert.False(e.Cast(DrawKind.Sword));
            e.Affinity=Element.Water;
            Advance(e,40);
            Assert.Greater(e.Exposed,0);
            Assert.AreEqual(Encounter.MaxBoss-31,e.Health);
        }

        [Test]
        public void LossFreezesWithoutVictory()
        {
            var e=Start();
            e.BossDefeated+=_=>Assert.Fail();
            Advance(e,1000);
            Assert.AreEqual(Move.Dead,e.Action);
            Assert.False(e.Cast(DrawKind.Shield));
        }

        [Test]
        public void ArenaBoundsAndSeparation()
        {
            var e=Start();
            for(int i=0;i<480;i++)
            {
                e.Tick(new Command {Direction=Vector3.back,Dodge=i%90==0});
                Assert.LessOrEqual(e.Player.magnitude+Encounter.PlayerRadius,Encounter.Arena+.001f);
                Assert.LessOrEqual(e.Boss.magnitude+Encounter.BossRadius,Encounter.Arena+.001f);
                Assert.GreaterOrEqual(Vector3.Distance(e.Player,e.Boss),Encounter.PlayerRadius+Encounter.BossRadius-.001f);
            }
        }

        [Test]
        public void UnlockedStrikeCanMiss()
        {
            var e=Start();
            e.Locked=false;
            e.Tick(new Command{Direction=Vector3.back,Light=true});
            Advance(e,28);
            Assert.AreEqual(Encounter.MaxBoss,e.Health);
        }

        [Test]
        public void BothPhasesAndSingleVictory()
        {
            var e=Start();
            int count=0;
            e.BossDefeated+=id=>{Assert.AreEqual("kapok",id); count++;};
            bool warning=false;
            for(int i=0;i<1800;i++)
            {
                if(e.Second) e.Affinity=Element.Fire;
                warning|=e.Second && e.State==Beast.Warn;
                e.Tick(new Command{Direction=(e.Boss-e.Player).normalized,
                    Light=Vector3.Distance(e.Player,e.Boss)<2.9f,Shield=e.State==Beast.Warn});
            }
            Assert.True(warning);
            Assert.AreEqual(Beast.Dead,e.State);
            Assert.AreEqual(1,count);
        }
    }
}
