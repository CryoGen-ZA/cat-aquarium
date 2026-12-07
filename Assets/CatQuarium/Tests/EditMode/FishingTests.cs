using System;
using System.Collections.Generic;
using System.Reflection;
using CatQuarium.Fishing;
using CatQuarium.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatQuarium.Tests.EditMode
{
    public class FishingTests
    {
        private const float Step = 0.05f;

        private readonly List<Object> _assets = new List<Object>();
        private FishingSO _config;
        private FishSO _lakeFish;
        private FishSO _oceanFish;
        private FishingSession _session;
        private FishCatch? _caught;
        private LossReason? _lost;

        [SetUp]
        public void SetUp()
        {
            _lakeFish = CreateFish(WaterType.Lake);
            _oceanFish = CreateFish(WaterType.Ocean);
            _config = Track(ScriptableObject.CreateInstance<FishingSO>());
            SetFish(_lakeFish, _oceanFish);

            _session = new FishingSession(_config, () => 0.5f);
            _caught = null;
            _lost = null;
            _session.Caught += fishCatch => _caught = fishCatch;
            _session.Lost += reason => _lost = reason;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _assets)
            {
                Object.DestroyImmediate(asset);
            }

            _assets.Clear();
        }

        [Test]
        public void PickFishOnlyReturnsFishOfThatWater()
        {
            Assert.AreSame(_lakeFish, _config.PickFish(WaterType.Lake, 0.99f));
            Assert.AreSame(_oceanFish, _config.PickFish(WaterType.Ocean, 0f));
            Assert.IsNull(_config.PickFish(WaterType.River, 0.5f));
        }

        [Test]
        public void PickFishFollowsRarityWeights()
        {
            FishSO common = CreateFish(WaterType.Lake, 3f);
            SetFish(common, _lakeFish);

            Assert.AreSame(common, _config.PickFish(WaterType.Lake, 0.74f));
            Assert.AreSame(_lakeFish, _config.PickFish(WaterType.Lake, 0.76f));
        }

        [Test]
        public void FishTooLongForAnAquariumNeverBite()
        {
            SetField(_lakeFish, "lengthRangeCm", new Vector2(10f, _config.MaxAquariumLengthCm + 1f));

            Assert.IsNull(_config.PickFish(WaterType.Lake, 0.5f));
        }

        [Test]
        public void ConfiguredFishFitAnAquariumAndEveryWaterHasSeveral()
        {
            FishingSO config = AssetDatabase.LoadAssetAtPath<FishingSO>("Assets/CatQuarium/Config/Fishing.asset");
            Dictionary<WaterType, int> speciesPerWater = new Dictionary<WaterType, int>();
            foreach (FishSO fish in config.Fish)
            {
                Assert.LessOrEqual(fish.LengthRangeCm.y, config.MaxAquariumLengthCm, fish.name);
                speciesPerWater.TryGetValue(fish.Water, out int count);
                speciesPerWater[fish.Water] = count + 1;
            }

            foreach (WaterType water in (WaterType[])Enum.GetValues(typeof(WaterType)))
            {
                Assert.IsTrue(speciesPerWater.TryGetValue(water, out int count) && count > 1, water.ToString());
            }
        }

        [Test]
        public void ChargingLongerCastsFaster()
        {
            _session.BeginCharge();
            _session.Tick(_config.ChargeTime * 2f, true);

            Assert.AreEqual(_config.MaxCastSpeed, _session.ReleaseCast(), 0.001f);
            Assert.AreEqual(FishingState.Casting, _session.State);
        }

        [Test]
        public void IgnoringABiteLosesTheFish()
        {
            WaitForBite();
            Advance(_config.HookWindow + Step, false);

            Assert.AreEqual(LossReason.MissedBite, _lost);
            Assert.AreEqual(FishingState.Idle, _session.State);
        }

        [Test]
        public void StrikingBeforeABiteReelsInWithoutALoss()
        {
            Cast();
            _session.Hook();

            Assert.AreEqual(FishingState.Idle, _session.State);
            Assert.IsNull(_lost);
        }

        [Test]
        public void ReelingWithoutEasingOffSnapsTheLine()
        {
            Hook();
            Advance(20f, true);

            Assert.AreEqual(LossReason.LineSnapped, _lost);
            Assert.IsNull(_caught);
        }

        [Test]
        public void LeavingTheLineSlackLosesTheFish()
        {
            Hook();
            Advance(20f, false);

            Assert.AreEqual(LossReason.GotAway, _lost);
        }

        [Test]
        public void ManagingTensionCatchesTheFish()
        {
            Hook();
            for (int i = 0; i < 2000 && _session.State == FishingState.Reeling; i++)
            {
                _session.Tick(Step, _session.Tension < 0.7f);
            }

            Assert.IsNull(_lost);
            Assert.AreSame(_lakeFish, _caught?.Species);
            Assert.AreEqual(FishingState.Idle, _session.State);
        }

        private void Cast()
        {
            _session.BeginCharge();
            _session.ReleaseCast();
            _session.Land(WaterType.Lake);
        }

        private void WaitForBite()
        {
            Cast();
            for (int i = 0; i < 1000 && _session.State == FishingState.Waiting; i++)
            {
                _session.Tick(Step, false);
            }

            Assert.AreEqual(FishingState.Bite, _session.State);
        }

        private void Hook()
        {
            WaitForBite();
            _session.Hook();
        }

        private void Advance(float seconds, bool reeling)
        {
            for (float time = 0f; time < seconds; time += Step)
            {
                _session.Tick(Step, reeling);
            }
        }

        private FishSO CreateFish(WaterType water, float rarity = 1f)
        {
            FishSO fish = Track(ScriptableObject.CreateInstance<FishSO>());
            SetField(fish, "water", water);
            SetField(fish, "rarityWeight", rarity);
            return fish;
        }

        private void SetFish(params FishSO[] fish)
        {
            SetField(_config, "fish", fish);
        }

        // Reflection rather than SerializedObject, which runs OnValidate on deliberately partial fixtures.
        private static void SetField(Object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private T Track<T>(T asset) where T : Object
        {
            _assets.Add(asset);
            return asset;
        }
    }
}
