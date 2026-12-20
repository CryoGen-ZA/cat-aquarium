using System.Collections.Generic;
using System.Text;
using CatQuarium.Shop.Checkout;
using CatQuarium.Shop.Economy;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Shop.Stock;
using CatQuarium.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Customers
{
    /// <summary>
    /// What can be seen of a customer on every machine: the bubble over its head, and its goods in its paws or on the
    /// counter.
    /// </summary>
    public class CustomerDisplay : MonoBehaviour
    {
        // How long a fish model is in its bag, in metres.
        private const float BagFishLength = 0.15f;
        // Any bigger and a fish would poke out of its bag.
        private const float BagMaxSize = 1.2f;
        private const float CarrySpacing = 0.22f;
        private const float ItemTouchSize = 0.24f;

        [SerializeField] private Customer customer;
        [SerializeField] private ProductCatalogSO products;
        [SerializeField] private FishingSO fishing;
        [SerializeField] private Transform carryPoint;
        [SerializeField] private GameObject body;
        [Tooltip("A fish in a bag. Its part called Fish takes the species' colour.")]
        [SerializeField] private GameObject fishBag;
        [SerializeField] private GameObject bubble;
        [SerializeField] private UIDocument bubbleDocument;
        [SerializeField] private DocumentLabel bubbleText;

        private readonly List<CounterItem> _items = new List<CounterItem>();
        private readonly StringBuilder _text = new StringBuilder();

        private bool _dirty;
        private bool _atGlass;

        internal void MakeRoom(bool atGlass)
        {
            _atGlass = atGlass;
            body.SetActive(!atGlass);
            carryPoint.gameObject.SetActive(!atGlass);
            _dirty = true;
        }

        private void OnValidate()
        {
            if (body == null || carryPoint == null)
            {
                Debug.LogError($"{name}: needs a body and carry point to clear the view at the glass.", this);
            }
        }

        private void OnEnable()
        {
            customer.Changed += MarkDirty;
            _dirty = true;
        }

        private void OnDisable()
        {
            customer.Changed -= MarkDirty;
            Clear();
        }

        private void LateUpdate()
        {
            if (!customer.IsSpawned) return;

            // Several changes often arrive together; draw them once.
            if (_dirty)
            {
                _dirty = false;
                ShowGoods();
                ShowBubble();
            }

            Camera view = Camera.main;
            if (view == null || !bubble.activeSelf) return;

            Vector3 away = bubble.transform.position - view.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.01f)
            {
                bubble.transform.rotation = Quaternion.LookRotation(away);
            }
        }

        private void MarkDirty()
        {
            _dirty = true;
        }

        private void ShowGoods()
        {
            // Goods are only ever added at the end, or all removed.
            if (customer.GoodsCount < _items.Count)
            {
                Clear();
            }

            while (_items.Count < customer.GoodsCount)
            {
                _items.Add(CreateItem(_items.Count));
            }

            for (int i = 0; i < _items.Count; i++)
            {
                Place(_items[i], i, customer.GetGoods(i).Stage);
            }
        }

        private CounterItem CreateItem(int index)
        {
            Goods goods = customer.GetGoods(index);
            GameObject item = new GameObject("Goods");
            GameObject visual = Instantiate(goods.IsFish ? fishBag : products.Products[goods.Item].Visual,
                item.transform);
            visual.transform.localPosition = Vector3.zero;
            if (goods.IsFish)
            {
                Tint(visual, goods);
            }

            BoxCollider touch = item.AddComponent<BoxCollider>();
            touch.isTrigger = true;
            touch.center = new Vector3(0f, ItemTouchSize * 0.5f, 0f);
            touch.size = Vector3.one * ItemTouchSize;
            CounterItem counterItem = item.AddComponent<CounterItem>();
            counterItem.Set(customer, index, customer.NameOf(goods.IsFish, goods.Item));
            return counterItem;
        }

        private void Tint(GameObject visual, Goods goods)
        {
            Transform fish = visual.transform.Find("Fish");
            if (fish == null) return;

            FishSO species = fishing.Fish[goods.Item];
            fish.localScale = Vector3.one * Mathf.Min(species.Size, BagMaxSize);
            FishLook.Dress(fish, species, goods.Fish.Mutated, BagFishLength, new MaterialPropertyBlock());
        }

        private void Place(CounterItem item, int index, GoodsStage stage)
        {
            Transform itemTransform = item.transform;
            item.gameObject.SetActive(stage != GoodsStage.Bagged);
            if (stage == GoodsStage.Carried)
            {
                itemTransform.SetParent(carryPoint, false);
                itemTransform.localPosition =
                    new Vector3((index % 2 - 0.5f) * CarrySpacing, index / 2 * CarrySpacing, 0f);
                itemTransform.localRotation = Quaternion.identity;
            }
            else if (customer.Till != null)
            {
                itemTransform.SetParent(null);
                customer.Till.CounterSlot(index, stage == GoodsStage.Scanned, out Vector3 position, out Quaternion rotation);
                itemTransform.SetPositionAndRotation(position, rotation);
            }

            // Out of reach while still in its paws.
            item.GetComponent<Collider>().enabled = stage != GoodsStage.Carried;
        }

        private void Clear()
        {
            foreach (CounterItem item in _items)
            {
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }

            _items.Clear();
        }

        private void ShowBubble()
        {
            _text.Clear();
            bool wantsMatter = customer.Step == CustomerStep.Walking || customer.Step == CustomerStep.WaitingForFish;
            for (int i = 0; wantsMatter && i < customer.WantCount; i++)
            {
                Want want = customer.GetWant(i);
                string name = customer.NameOf(want.IsFish, want.Item);
                if (want.State == WantState.Pending && want.Preference != FishPreference.None)
                {
                    name = ShoppingRules.Request(want.Preference, fishing.Fish[want.Item]);
                }

                if (want.State == WantState.Got)
                {
                    AddLine($"<color=#8CE08C><s>{name}</s></color>");
                }
                else if (want.State == WantState.GivenUp)
                {
                    AddLine($"<color=#888888><s>{name}</s></color>");
                }
                else
                {
                    AddLine(i == customer.CurrentWant ? $"<color=#FFDE5A>> {name}</color>" : name);
                }
            }

            switch (customer.Step)
            {
                case CustomerStep.Queuing:
                    AddLine("Waiting to pay");
                    break;
                case CustomerStep.Scanning:
                    AddLine("Ring me up, please");
                    break;
                case CustomerStep.Paying:
                    AddLine($"Here's {Money.Format(customer.Cash)}");
                    break;
            }

            string remark = Say(customer.Remark);
            if (remark != null)
            {
                AddLine($"<i>{remark}</i>");
            }

            if (customer.IsGrumbling && customer.Step != CustomerStep.Leaving)
            {
                AddLine("<i>It's filthy in here!</i>");
            }

            bool show = !_atGlass && _text.Length > 0;
            bubble.SetActive(show);
            if (!show) return;

            bubbleText.Text = _text.ToString();
            VisualElement root = bubbleDocument.rootVisualElement;
            if (root == null) return;

            root.Q("patience").EnableInClassList("hidden", !customer.IsWaiting);
            VisualElement fill = root.Q("patienceFill");
            fill.style.width = Length.Percent(customer.Patience * 100f);
            fill.EnableInClassList("patience__fill--low", customer.Patience < 0.35f);
        }

        private void AddLine(string line)
        {
            if (_text.Length > 0)
            {
                _text.Append('\n');
            }

            _text.Append(line);
        }

        private static string Say(Remark remark)
        {
            switch (remark)
            {
                case Remark.TooPricey: return "Too pricey!";
                case Remark.SoldOut: return "None left...";
                case Remark.NothingForMe: return "Nothing for me today";
                case Remark.NotEnoughChange: return "That's not enough!";
                case Remark.WaitedTooLong: return "I've waited too long!";
                case Remark.Reserved: return "That one's reserved. Another one?";
                case Remark.Thanks: return "Thank you!";
                default: return null;
            }
        }
    }
}
