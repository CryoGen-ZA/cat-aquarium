using CatQuarium.Aquatics.Fishing;
using CatQuarium.Aquatics.Tanks;
using CatQuarium.Editor;
using UnityEditor;
using UnityEngine.UIElements;
using CatQuarium.Shop.Customers;
using CatQuarium.Shop.Economy;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FishServiceTests
    {
        [Test]
        public void PlayerAndCustomerHaveTheServiceViewAndControls()
        {
            GameObject player = ContentAssets.Find<GameObject>("Player");
            HandOverPanel panel = player.GetComponentInChildren<HandOverPanel>(true);
            SerializedObject fields = new SerializedObject(panel);
            Assert.IsInstanceOf<Camera>(fields.FindProperty("view").objectReferenceValue);
            Assert.IsInstanceOf<PlayerFishBucket>(fields.FindProperty("bucket").objectReferenceValue);
            UIDocument document = panel.GetComponent<UIDocument>();
            VisualElement service = document.visualTreeAsset.CloneTree().Q("handOverPanel");
            foreach (string part in new[] { "fishSources", "fishService", "scoop", "bagStage", "bagWater",
                         "bagBand", "bagFish", "serviceRequest", "serviceHint" })
            {
                Assert.IsNotNull(service.Q(part), part);
            }

            CustomerDisplay display = ContentAssets.Find<GameObject>("Customer").GetComponent<CustomerDisplay>();
            Assert.IsNotNull(new SerializedObject(display).FindProperty("body").objectReferenceValue);
        }

        [TestCase("SmallTank")]
        [TestCase("MediumTank")]
        [TestCase("LargeTank")]
        public void SaleTankHasFishAndGlassForTheNet(string name)
        {
            FishTank tank = ContentAssets.Find<TankSO>(name).Prefab.GetComponent<FishTank>();
            Assert.IsNotNull(tank.GetComponentInChildren<TankFishView>());
            Assert.IsNotNull(tank.GetComponentInChildren<TankAlgaeView>());
        }

        [Test]
        public void EveryPreferenceHasAValidInStockAnswer()
        {
            foreach (FishSO fish in ContentAssets.Find<FishingSO>("Fishing").Fish)
            {
                for (int trait = 0; trait < 3; trait++)
                {
                    FishPreference request = ShoppingRules.PreferenceFor(fish, trait);
                    Assert.AreNotEqual(FishPreference.None, request);
                    Assert.IsTrue(ShoppingRules.Accepts(request, fish, fish));
                }
            }
        }

        [Test]
        public void AdviceAllowsOnlySuitableAlternatives()
        {
            FishSO guppy = ContentAssets.Find<FishSO>("Guppy");
            FishSO goldfish = ContentAssets.Find<FishSO>("Goldfish");
            Assert.IsFalse(ShoppingRules.Accepts(FishPreference.None, guppy, goldfish));
            Assert.IsTrue(ShoppingRules.Accepts(FishPreference.Freshwater, guppy, goldfish));
            Assert.IsFalse(ShoppingRules.Accepts(FishPreference.Small, guppy, goldfish));
            Assert.IsFalse(ShoppingRules.Accepts(FishPreference.Marine, guppy, guppy));
        }

        [Test]
        public void PerfectBandIncludesItsEdgesAndOtherFillsStillEarnServiceTips()
        {
            CustomerSO config = ScriptableObject.CreateInstance<CustomerSO>();
            try
            {
                Assert.AreEqual(0, ShoppingRules.Tip(config, false, false, 0.1f));
                Assert.AreEqual(Money.PerFin, ShoppingRules.Tip(config, false, false, 0.55f));
                Assert.AreEqual(3 * Money.PerFin, ShoppingRules.Tip(config, true, true, 0.8f));
                Assert.AreEqual(2 * Money.PerFin, ShoppingRules.Tip(config, true, true, 1f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
