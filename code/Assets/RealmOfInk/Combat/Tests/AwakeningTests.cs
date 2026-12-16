using NUnit.Framework;
using UnityEngine;

namespace RealmOfInk.Combat.Tests
{
    public sealed class AwakeningTests
    {
        [Test]
        public void MidStrokeCrossesThinWallBetweenFrames()
        {
            var box=new Bounds(new Vector3(0,0,5),new Vector3(.2f,.5f,.02f));
            Assert.IsTrue(StrokeSweep.Contact(Vector3.left,Vector3.right,Vector3.forward*10,box,Vector3.zero,out float t,out var hit));
            Assert.AreEqual(.499f,t,.0001f);
            Assert.AreEqual(4.99f,hit.z,.0001f);
            Assert.AreEqual(0,hit.x,.0001f);
        }

        [Test]
        public void EmptyCenterOfLoopAndGapBetweenStrokesStayEmpty()
        {
            var box=new Bounds(Vector3.forward*4,Vector3.one);
            for(int i=0;i<4;i++)
            {
                var q=Quaternion.Euler(0,0,i*90);
                Assert.IsFalse(StrokeSweep.Contact(q*(Vector3.up+Vector3.left),q*(Vector3.up+Vector3.right),
                    Vector3.forward*9,box,Vector3.zero,out _,out _));
            }
        }

        [Test]
        public void MovingEnemyAndStrokeMeetAtTheSameTime()
        {
            var box=new Bounds(new Vector3(-3,0,3),Vector3.one*.2f);
            Assert.IsTrue(StrokeSweep.Contact(Vector3.up,Vector3.down,Vector3.forward*6,box,Vector3.right*6,out _,out _));
            Assert.IsFalse(StrokeSweep.Contact(Vector3.up,Vector3.down,Vector3.forward*6,box,Vector3.right*2,out _,out _));
        }

        [Test]
        public void InkUsesBossPhaseLimitsAndFlightCanLand()
        {
            var f=new Encounter("test",Vector3.back*4,Vector3.forward*4);
            f.Lift(10);
            Assert.AreEqual(7.5f,f.Body.y);
            f.Lift(-11);
            Assert.AreEqual(0,f.Body.y);
            for(int i=0;i<8;i++) f.InkImpact(true);
            Assert.AreEqual(Beast.Transform,f.State);
            Assert.AreEqual(180,f.Health);
            Assert.Greater(f.Ward,0);
            for(int i=0;i<84;i++) f.Tick(default);
            for(int i=0;i<5;i++) f.InkImpact(false);
            Assert.AreEqual(Beast.Dead,f.State);
        }

        [Test]
        public void StormMarkersLockThenResolveAtTheMarkedPoint()
        {
            var standing=new StormPack();
            var dodging=new StormPack();
            for(int i=0;i<160;i++)
            {
                standing.Step(.01f,Vector3.zero);
                dodging.Step(.01f,Vector3.zero);
            }
            Assert.Greater(dodging.Warning[0],0);
            for(int i=0;i<96;i++)
            {
                standing.Step(.01f,Vector3.zero);
                dodging.Step(.01f,Vector3.right*4);
            }
            Assert.AreEqual(87,standing.Life);
            Assert.AreEqual(100,dodging.Life);
            Assert.AreEqual(1,dodging.Lost);
        }

        [Test]
        public void ChainsHitEveryEnemyAndLoopsProtectThePlayer()
        {
            var pack=new StormPack();
            Assert.IsTrue(pack.Cast(2,false,false,3,true));
            CollectionAssert.AreEqual(new[]{3,5,18,5,3},pack.Health);
            Assert.Greater(pack.Guard,0);
            Assert.IsTrue(pack.Cast(2,true,false));
            Assert.AreEqual(3,pack.Alive);
            Assert.IsFalse(pack.Cast(2,true,false));
            Assert.IsFalse(pack.Cast(0,false,false));
            for(int i=0;i<4;i++) pack.Cast(2,false,false,3);
            Assert.IsTrue(pack.Cleared);
            Assert.AreEqual(-1,pack.Aim(Vector3.zero,Vector3.forward));
        }

        [Test]
        public void SingleStrokeDamagesTheFirstContactAlone()
        {
            var pack=new StormPack();
            Assert.IsTrue(pack.Cast(0,false,false,1));
            CollectionAssert.AreEqual(new[]{0,8,24,8,6},pack.Health);
        }

        [Test]
        public void IdlePlayerCanLoseTheStormEncounter()
        {
            var pack=new StormPack();
            for(int i=0;i<300;i++) pack.Step(.1f,Vector3.zero);
            Assert.IsTrue(pack.Failed);
            Assert.AreEqual(0,pack.Life);
            Assert.IsFalse(pack.Cast(2,true,true));
        }

        [Test]
        public void GoldRequiresSurgeAndLastWaveNeedsDragon()
        {
            var sky = new SkyRift();
            for(int i=0;i<6;i++) Assert.IsTrue(sky.Advance(.3f,true,false,false));
            Assert.IsFalse(sky.Advance(.3f,true,false,false));
            for(int i=0;i<6;i++) Assert.IsTrue(sky.Advance(.3f,!sky.Gold,sky.Gold,false));
            Assert.IsFalse(sky.Advance(.3f,true,true,false));
            Assert.IsTrue(sky.Advance(.3f,false,false,true));
            Assert.IsTrue(sky.Clear);
            Assert.IsFalse(sky.Advance(2,true,true,true));
        }

        [Test]
        public void TimeoutRestartsJustTheCurrentWave()
        {
            var sky=new SkyRift();
            for(int i=0;i<6;i++) sky.Advance(.3f,true,false,false);
            sky.Advance(7,false,false,false);
            Assert.AreEqual(2,sky.Wave);
            Assert.AreEqual(0,sky.Broken);
            Assert.AreEqual(1,sky.Misses);
        }

        [Test]
        public void CounterFillsSpiritAndDragonConsumesItOnce()
        {
            var fight = new Encounter("test",Vector3.zero,Vector3.forward*2.5f);
            for(int i=0;i<55;i++) fight.Tick(default);
            fight.Tick(new Command { Surge=true });
            Assert.AreEqual(100f,fight.Spirit);
            Assert.IsTrue(fight.Invincible);
            Assert.AreEqual(316f,fight.Health);
            fight.Tick(new Command { Dragon=true });
            Assert.AreEqual(0f,fight.Spirit);
            Assert.AreEqual(248f,fight.Health);
            for(int i=0;i<10;i++) fight.Tick(new Command { Dragon=true, Surge=true });
            Assert.AreEqual(248f,fight.Health);
            Assert.AreEqual(2,fight.BestCombo);
            Assert.AreEqual(100f,fight.HP);
        }

        [Test]
        public void RushClosesDistanceAndHonoursCooldown()
        {
            var fight=new Encounter("test",Vector3.back*4,Vector3.forward*4);
            fight.Tick(new Command { Dragon=true });
            Assert.AreEqual(360f,fight.Health);
            fight.Tick(new Command { Surge=true });
            Assert.Less(Vector3.Distance(fight.Player,fight.Boss),2.5f);
            Assert.AreEqual(336f,fight.Health);
            fight.Tick(new Command { Surge=true });
            Assert.AreEqual(336f,fight.Health);
            Assert.Greater(fight.SurgeCooldown,2f);
        }
    }
}
