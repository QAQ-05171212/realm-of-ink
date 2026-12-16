using NUnit.Framework;
using UnityEngine;

namespace RealmOfInk.Combat.Tests
{
    public sealed class AwakeningTests
    {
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
