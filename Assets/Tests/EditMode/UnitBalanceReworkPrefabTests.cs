using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace WordOnline.Tests
{
    public class UnitBalanceReworkPrefabTests
    {
        [Test]
        public void RockGolemUsesGuardFramesAndRetainsAttackFrames()
        {
            var prefab = Resources.Load<GameObject>("Prefabs/RockGolem");
            var pose = prefab.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "GroundedUnitPoseController");
            var data = new SerializedObject(pose);
            var walk = data.FindProperty("walkFrames");
            var attack = data.FindProperty("attackFrames");
            for (int i = 0; i < walk.arraySize; i++)
                StringAssert.StartsWith("RockGolemGuard", walk.GetArrayElementAtIndex(i).objectReferenceValue.name);
            Assert.AreEqual("RockGolem2", attack.GetArrayElementAtIndex(0).objectReferenceValue.name);
        }

        [Test]
        public void NewUnitAndStoneProjectileHaveDedicatedArtwork()
        {
            var sapling = Resources.Load<GameObject>("Prefabs/SaplingGolem");
            Assert.NotNull(sapling);
            Assert.NotNull(Resources.Load<Sprite>("Game/sprites/SaplingGolem"));
            var stone = Resources.Load<GameObject>("Projectiles/RockMageShot");
            Assert.NotNull(stone);
            Assert.IsTrue(stone.GetComponentsInChildren<SpriteRenderer>(true)
                .Any(r => r.sprite != null && r.sprite.name == "RockMageShard"));
            Assert.NotNull(Resources.Load<GameObject>("Prefabs/Effects/RockMageImpact"));
        }

        [Test]
        public void SnareHasSixFramesAndMagmaAuraHasAnimation()
        {
            var snare = Resources.Load<GameObject>("Prefabs/Effects/Snared");
            var animation = snare.GetComponentsInChildren<MonoBehaviour>(true)
                .Single(c => c.GetType().Name == "SpriteFrameAnimator");
            var data = new SerializedObject(animation);
            Assert.AreEqual(6, data.FindProperty("frames").arraySize);
            Assert.IsInstanceOf<Image>(data.FindProperty("image").objectReferenceValue);
            Assert.IsFalse(data.FindProperty("loop").boolValue);
            var magma = Resources.Load<GameObject>("Prefabs/MagmaSpirit");
            Assert.IsTrue(magma.GetComponentsInChildren<MonoBehaviour>(true)
                .Any(c => c != null && c.GetType().Name == "IdleAuraEffect"));
        }

        [Test]
        public void PullChargeGaugeAndRemovedWetAuraAreWiredInPrefabs()
        {
            var ent = Resources.Load<GameObject>("Prefabs/EvilEnt");
            var gauge = ent.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(c => c != null && c.GetType().Name == "ServedObjectGaugeBar")
                .Select(c => new SerializedObject(c))
                .Single(c => c.FindProperty("gaugeCategory").stringValue == "PULL_CHARGES");
            Assert.IsFalse(gauge.FindProperty("useTeamColors").boolValue);
            var dragon = Resources.Load<GameObject>("Prefabs/CloudDragon");
            Assert.IsFalse(dragon.GetComponentsInChildren<Transform>(true).Any(t => t.name == "cloud"));
        }
    }
}
