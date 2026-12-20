using System;
using System.Collections.Generic;
using System.Reflection;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Environment.World;
using CatQuarium.Editor;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatQuarium.Tests.EditMode
{
    public class FishingTests
    {
        private const float Step = 0.05f;
        private const float CastDistance = 20f;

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
        public void EveryWaterHasSeveralConfiguredFish()
        {
            FishingSO config = ContentAssets.Find<FishingSO>("Fishing");
            Dictionary<WaterType, int> speciesPerWater = new Dictionary<WaterType, int>();
            foreach (FishSO fish in config.Fish)
            {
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
            _session.Tick(_config.ChargeTime * 2f, Vector2.zero, true);

            Assert.AreEqual(_config.MaxCastSpeed, _session.ReleaseCast(), 0.001f);
            Assert.AreEqual(FishingState.Casting, _session.State);
        }

        [Test]
        public void IgnoringABiteLosesTheFish()
        {
            WaitForBite();
            Advance(_config.HookWindow + Step, Vector2.zero, false);

            Assert.AreEqual(LossReason.MissedBite, _lost);
            Assert.AreEqual(FishingState.Idle, _session.State);
        }

        [Test]
        public void StrikingBeforeABiteReelsInWithoutALoss()
        {
            Cast();
            _session.Hook(CastDistance);

            Assert.AreEqual(FishingState.Idle, _session.State);
            Assert.IsNull(_lost);
        }

        [Test]
        public void LeaningIntoThePullSnapsTheLine()
        {
            Hook();
            Fight(30f, -1f, false);

            Assert.AreEqual(LossReason.LineSnapped, _lost);
            Assert.IsNull(_caught);
        }

        [Test]
        public void IgnoringTheFightSnapsTheLine()
        {
            Hook();
            Advance(10f, Vector2.zero, false);

            Assert.AreEqual(LossReason.LineSnapped, _lost);
        }

        [Test]
        public void TheFishNeverRestsWhileItFights()
        {
            int step = 0;
            float[] values = { 0.2f, 0.3f, 0.7f, 0.9f, 0.1f };
            _session = new FishingSession(_config, () => values[step++ % values.Length]);
            _session.Lost += reason => _lost = reason;
            Hook();
            bool left = false;
            bool right = false;
            for (float time = 0f; time < _config.MinFightTime && _session.State == FishingState.Reeling; time += Step)
            {
                _session.Tick(Step, CounterLean(1f), false);
                if (_session.IsTired) break;

                Assert.IsTrue(_session.IsFishPulling);
                float x = Mathf.Cos(_session.PullAngle);
                Assert.AreEqual(1f, Mathf.Abs(x), 0.001f);
                Assert.AreEqual(0f, Mathf.Sin(_session.PullAngle), 0.001f);
                left |= x < 0f;
                right |= x > 0f;
            }

            Assert.IsTrue(left && right);
            Assert.IsNull(_lost);
        }

        [Test]
        public void ReelingBeforeTheFishTiresSnapsTheLine()
        {
            Hook();
            Advance(5f, Vector2.zero, true);

            Assert.AreEqual(LossReason.LineSnapped, _lost);
            Assert.IsNull(_caught);
        }

        [Test]
        public void AShortReelDuringAFightDoesNotSnapTheLine()
        {
            Hook();
            Advance(0.5f, Vector2.zero, true);

            Assert.IsNull(_lost);
            Assert.AreEqual(FishingState.Reeling, _session.State);
        }

        [Test]
        public void TheFishFightsAsSoonAsItIsHooked()
        {
            Hook();

            Assert.IsTrue(_session.IsFishPulling);
        }

        [Test]
        public void LeaningAwayTiresTheFish()
        {
            Hook();
            for (int i = 0; i < 1000 && !_session.IsTired; i++)
            {
                _session.Tick(Step, CounterLean(1f), false);
            }

            Assert.IsTrue(_session.IsTired);
            Assert.LessOrEqual(_session.Stamina, _config.TiredThreshold);
            Assert.IsFalse(_session.IsFishPulling);
            Assert.IsNull(_lost);
        }

        [Test]
        public void ATiredFishRecoversIfNotReeledIn()
        {
            Hook();
            Fight(40f, 1f, false, () => _session.IsTired);
            Assert.IsTrue(_session.IsTired);

            for (int i = 0; i < 400 && _session.IsTired; i++)
            {
                _session.Tick(Step, Vector2.zero, false);
            }

            Assert.IsFalse(_session.IsTired);
            Assert.GreaterOrEqual(_session.Stamina, _config.RecoveredThreshold);
        }

        [Test]
        public void ATiredFishRecoversAndFightsAgainEvenWhileReeledIn()
        {
            Hook();
            Fight(40f, 1f, false, () => _session.IsTired);
            Assert.IsTrue(_session.IsTired);

            for (int i = 0; i < 1000 && _session.IsTired && _session.State == FishingState.Reeling; i++)
            {
                _session.Tick(Step, Vector2.zero, false);
            }

            Assert.IsFalse(_session.IsTired);
            Assert.IsTrue(_session.IsFishPulling);
        }

        [Test]
        public void TurningAroundSwitchesThePullSideAndKeepsPulling()
        {
            Hook();
            float before = Mathf.Cos(_session.PullAngle);

            _session.TurnAround();

            Assert.AreEqual(-before, Mathf.Cos(_session.PullAngle), 0.001f);
            Assert.IsTrue(_session.IsFishPulling);
        }

        [Test]
        public void TheFishFightsForAtLeastTheMinimumTime()
        {
            Hook();
            float elapsed = 0f;
            while (!_session.IsTired && _session.State == FishingState.Reeling && elapsed < 60f)
            {
                _session.Tick(Step, CounterLean(1f), false);
                elapsed += Step;
            }

            Assert.IsTrue(_session.IsTired);
            Assert.GreaterOrEqual(elapsed, _config.MinFightTime - Step);
            Assert.Less(elapsed, _config.MinFightTime + 1.5f);
        }

        [Test]
        public void ACastCloserThanTheMinimumFails()
        {
            _session.BeginCharge();
            _session.ReleaseCast();
            _session.Land(WaterType.Lake, _config.MinCastDistance - 0.1f);

            Assert.AreEqual(LossReason.TooClose, _lost);
            Assert.AreEqual(FishingState.Idle, _session.State);
        }

        [Test]
        public void ACastAtTheMinimumDistanceWaitsForABite()
        {
            _session.BeginCharge();
            _session.ReleaseCast();
            _session.Land(WaterType.Lake, _config.MinCastDistance);

            Assert.IsNull(_lost);
            Assert.AreEqual(FishingState.Waiting, _session.State);
        }

        [Test]
        public void ProgressRunsFromHookedToLanded()
        {
            Hook();

            Assert.AreEqual(CastDistance, _session.Distance, 0.001f);
            Assert.AreEqual(ProgressAt(CastDistance), _session.Progress, 0.001f);
            Assert.Greater(_session.Progress, 0f);
            Assert.Less(_session.Progress, 1f);
            Assert.AreEqual(1f, ProgressAt(_config.CatchDistance), 0.001f);
            Assert.AreEqual(0f, ProgressAt(CastDistance + _config.DragLimit), 0.001f);
            Assert.Greater(ProgressAt(10f), ProgressAt(15f));
        }

        [Test]
        public void ReelingATiredFishBringsTheBobberInAndLandsIt()
        {
            Hook();
            Fight(40f, 1f, false, () => _session.IsTired);
            Assert.IsTrue(_session.IsTired);
            float distance = _session.Distance;

            _session.Tick(1f, Vector2.zero, true);
            Assert.Less(_session.Distance, distance);

            Advance(20f, Vector2.zero, true);
            Assert.AreSame(_lakeFish, _caught?.Species);
            Assert.LessOrEqual(_session.Distance, _config.CatchDistance + 0.01f);
        }

        [Test]
        public void AFishLeftToPullDragsTheBobberOutOnlyToTheLimit()
        {
            Hook();
            float start = _session.Distance;
            Fight(2f, 0.5f, false);
            Assert.Greater(_session.Distance, start);

            float farthest = _session.Distance;
            while (!_session.IsTired && _session.State == FishingState.Reeling)
            {
                _session.Tick(Step, CounterLean(0.5f), false);
                farthest = Mathf.Max(farthest, _session.Distance);
            }

            Assert.LessOrEqual(farthest, start + _config.DragLimit);
            Assert.Greater(_session.Progress, 0f);
            Assert.IsNull(_lost);
            Assert.IsTrue(_session.IsTired);
        }

        [Test]
        public void TiringTheFishThenReelingCatchesIt()
        {
            WaitForBite();
            LandFish();
            Assert.IsNull(_lost);
            Assert.AreSame(_lakeFish, _caught?.Species);
            Assert.AreEqual(FishingState.Idle, _session.State);
        }

        [Test]
        public void RipplesRespectWaterRadiusAndGoldenCentre()
        {
            FishingHotspot spot = new FishingHotspot { Water = WaterType.Lake, Golden = true };
            Assert.AreEqual(HotspotHit.None, spot.Score(Vector3.zero, WaterType.River, 2f));
            Assert.AreEqual(HotspotHit.None, spot.Score(Vector3.right * 2.1f, WaterType.Lake, 2f));
            Assert.AreEqual(HotspotHit.Ring | HotspotHit.Golden,
                spot.Score(Vector3.right * 2f, WaterType.Lake, 2f));
            Assert.AreEqual(HotspotHit.Ring | HotspotHit.Golden | HotspotHit.Centre,
                spot.Score(Vector3.up, WaterType.Lake, 2f));
        }

        [Test]
        public void HotspotShortensWaitAndBonusesDoNotLeakToNextCast()
        {
            SetField(_config, "goldenMutationBonus", 0.6f);
            _session.BeginCharge();
            _session.ReleaseCast();
            _session.Land(WaterType.Lake, CastDistance, HotspotHit.Ring | HotspotHit.Centre | HotspotHit.Golden);
            Advance(2.2f, Vector2.zero, false);
            Assert.AreEqual(FishingState.Bite, _session.State);
            LandFish();
            Assert.IsTrue(_caught.Value.Mutated);
            Assert.Greater(_caught.Value.BaseQuality, 0.5f);

            Cast();
            Advance(2.2f, Vector2.zero, false);
            Assert.AreEqual(FishingState.Waiting, _session.State);
            Advance(2.5f, Vector2.zero, false);
            LandFish();
            Assert.IsFalse(_caught.Value.Mutated);
            Assert.AreEqual(0.5f, _caught.Value.BaseQuality);
        }

        private void LandFish()
        {
            _caught = null;
            _session.Hook(CastDistance);
            for (int i = 0; i < 4000 && _session.State == FishingState.Reeling; i++)
            {
                _session.Tick(Step, CounterLean(1f), _session.IsTired);
            }

            Assert.IsTrue(_caught.HasValue);
        }

        private void Cast()
        {
            _session.BeginCharge();
            _session.ReleaseCast();
            _session.Land(WaterType.Lake, CastDistance);
        }

        private void WaitForBite()
        {
            Cast();
            for (int i = 0; i < 1000 && _session.State == FishingState.Waiting; i++)
            {
                _session.Tick(Step, Vector2.zero, false);
            }

            Assert.AreEqual(FishingState.Bite, _session.State);
        }

        private void Hook()
        {
            WaitForBite();
            _session.Hook(CastDistance);
        }

        // What progress would be if the bobber were at the given distance, for a fish hooked at the cast distance.
        private float ProgressAt(float distance)
        {
            return Mathf.Clamp01(1f - (distance - _config.CatchDistance)
                                 / (CastDistance + _config.DragLimit - _config.CatchDistance));
        }

        private void Advance(float seconds, Vector2 fight, bool reeling)
        {
            for (float time = 0f; time < seconds; time += Step)
            {
                _session.Tick(Step, fight, reeling);
            }
        }

        // A lean along the fish's pull (-1 gives straight into it, 1 straight away), or none once it is tired.
        private Vector2 CounterLean(float alignment)
        {
            if (!_session.IsFishPulling) return Vector2.zero;

            Vector2 pull = new Vector2(Mathf.Cos(_session.PullAngle), Mathf.Sin(_session.PullAngle));
            return -pull * alignment;
        }

        private void Fight(float seconds, float alignment, bool reeling, Func<bool> stopWhen = null)
        {
            for (float time = 0f; time < seconds && _session.State == FishingState.Reeling; time += Step)
            {
                if (stopWhen != null && stopWhen()) return;

                _session.Tick(Step, CounterLean(alignment), reeling);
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
