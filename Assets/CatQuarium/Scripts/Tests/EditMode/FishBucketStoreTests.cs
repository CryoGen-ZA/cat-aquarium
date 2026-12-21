using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.Items;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FishBucketStoreTests
    {
        private FishBucketStore _store;

        [SetUp]
        public void SetUp()
        {
            _store = new GameObject("Store").AddComponent<FishBucketStore>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_store.gameObject);
        }

        [Test]
        public void EachPlayerHasTheirOwnBucket()
        {
            _store.For(1, 5).TryAdd(default);

            Assert.AreEqual(1, _store.For(1, 5).Count);
            Assert.AreEqual(0, _store.For(2, 5).Count);
        }

        [Test]
        public void AFullBucketDoesNotBlockOtherPlayers()
        {
            _store.For(1, 1).TryAdd(default);

            Assert.IsTrue(_store.For(1, 1).IsFull);
            Assert.IsTrue(_store.For(2, 1).TryAdd(default));
        }

        [Test]
        public void RemovingAPlayerLeavesTheOthers()
        {
            Inventory<FishCatch> staying = _store.For(1, 5);
            staying.TryAdd(default);
            _store.For(2, 5).TryAdd(default);

            _store.Remove(2);

            Assert.AreSame(staying, _store.For(1, 5));
            Assert.AreEqual(0, _store.For(2, 5).Count);
        }

        [Test]
        public void ANamedPlayerGetsTheirFishBackOnReturning()
        {
            _store.For(1, 5).TryAdd(default);
            _store.Identify(1, "tom");
            _store.Remove(1);

            _store.For(7, 5);
            _store.Identify(7, "tom");

            Assert.AreEqual(1, _store.For(7, 5).Count);
        }

        [Test]
        public void ANameInUseCannotTakeAnotherPlayersFish()
        {
            _store.For(1, 5).TryAdd(default);
            _store.Identify(1, "tom");

            _store.For(2, 5);
            _store.Identify(2, "tom");

            Assert.AreEqual(0, _store.For(2, 5).Count);
        }

        [Test]
        public void ARenamedPlayerGetsTheirFishBackUnderTheNewName()
        {
            _store.Keep("guid", new List<FishCatch> { default });

            Assert.IsTrue(_store.Rename("guid", "online"));
            _store.For(1, 5);
            _store.Identify(1, "online");

            Assert.AreEqual(1, _store.For(1, 5).Count);
        }

        [Test]
        public void RenamingLeavesTheOldNameEmpty()
        {
            _store.Keep("guid", new List<FishCatch> { default });
            _store.Rename("guid", "online");

            _store.For(1, 5);
            _store.Identify(1, "guid");

            Assert.AreEqual(0, _store.For(1, 5).Count);
        }

        [Test]
        public void RenamingNeverReplacesWhatTheNewNameHas()
        {
            _store.Keep("guid", new List<FishCatch> { default, default });
            _store.Keep("online", new List<FishCatch> { default });

            Assert.IsFalse(_store.Rename("guid", "online"));
            _store.For(1, 5);
            _store.Identify(1, "online");

            Assert.AreEqual(1, _store.For(1, 5).Count);
        }

        [Test]
        public void RenamingSomeoneUnknownDoesNothing()
        {
            Assert.IsFalse(_store.Rename("nobody", "online"));
        }

        [Test]
        public void ClearingForgetsEveryone()
        {
            _store.For(1, 5).TryAdd(default);

            _store.Clear();

            Assert.AreEqual(0, _store.For(1, 5).Count);
        }
    }
}
