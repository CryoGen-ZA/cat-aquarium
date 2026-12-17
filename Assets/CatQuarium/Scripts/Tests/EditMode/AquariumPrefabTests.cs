using System.Collections.Generic;
using System.Linq;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Upgrades;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class AquariumPrefabTests
    {
        private const string Buildings = "Assets/CatQuarium/Content/Environment/World/Buildings/";
        private GameObject _shop;

        [SetUp]
        public void Load()
        {
            _shop = PrefabUtility.LoadPrefabContents(Buildings + "PFB_Aquarium.prefab");
        }

        [TearDown]
        public void Unload()
        {
            PrefabUtility.UnloadPrefabContents(_shop);
        }

        [Test]
        public void ModelStaysLinkedWithNoDetachedCopiesOrTransformOverrides()
        {
            Transform slot = _shop.transform.Find("Model");
            Assert.AreEqual(1, slot.childCount);
            Transform model = slot.GetChild(0);
            Assert.AreEqual(PrefabAssetType.Model, PrefabUtility.GetPrefabAssetType(model.gameObject));
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(model.gameObject);
            string path = AssetDatabase.GetAssetPath(source);
            MeshFilter[] filters = _shop.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => AssetDatabase.GetAssetPath(f.sharedMesh) == path).ToArray();
            Assert.AreEqual(source.GetComponentsInChildren<MeshFilter>(true).Length, filters.Length);
            foreach (MeshFilter filter in filters)
            {
                Assert.IsTrue(filter.transform.IsChildOf(model), filter.name);
                MeshFilter original = PrefabUtility.GetCorrespondingObjectFromSource(filter);
                Assert.AreEqual(original.sharedMesh, filter.sharedMesh);
                Assert.AreEqual(original.transform.localPosition, filter.transform.localPosition);
                Assert.AreEqual(original.transform.localRotation, filter.transform.localRotation);
                Assert.AreEqual(original.transform.localScale, filter.transform.localScale);
            }
        }

        [Test]
        public void BarriersIncludeTheModelPartsAndTheirGameplayTargets()
        {
            var barriers = new List<GameObject>();
            _shop.GetComponent<UpgradeGate>().GetBarriers(barriers);
            Transform slot = _shop.transform.Find("Model");
            CollectionAssert.AreEquivalent(new[]
            {
                "Store_1_Partition", "Store_1_Shutters", "Store_2_Partition", "Store_2_Shutters",
                "Store_3_Partition", "Store_3_Shutters", "Breeding_1_Door", "Breeding_2_Partition"
            }, barriers.Where(b => b.transform.IsChildOf(slot)).Select(b => b.name));
            Assert.AreEqual(5, barriers.Count(b => b.GetComponent<Collider>() != null));
            Assert.AreEqual(3, barriers.Count(b => b.name == "Boards"));
        }

        [Test]
        public void PlacementReservesTheFullWidthOfTheImportedWindows()
        {
            BuildArea area = _shop.GetComponentInChildren<BuildArea>();
            var panes = _shop.transform.Find("Model").GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.name.StartsWith("Pane_")).ToArray();
            Assert.That(panes.Length, Is.GreaterThanOrEqualTo(5));
            foreach (Renderer pane in panes)
            {
                Bounds bounds = pane.bounds;
                Assert.Greater(bounds.size.x, 1f, pane.name);
                Vector3 edge = bounds.center + Vector3.right * (bounds.extents.x - 0.05f);
                Assert.IsTrue(area.CoversWindow(new Bounds(edge, Vector3.one * 0.02f)), pane.name);
            }
        }
    }
}
