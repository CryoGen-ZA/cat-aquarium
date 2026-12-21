using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.UI;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Upgrades;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Player.Menu
{
    /// The Fishdex tab: every species in a list, and what the player knows of the one chosen.
    internal class FishdexView
    {
        private const string Unknown = "???";
        // Apart from the catch banner's.
        private static readonly Vector3 RigPosition = new Vector3(20f, 10000f, 0f);

        private readonly PlayerFishBucket _bucket;
        private readonly Label _title;
        private readonly RowList _list;
        private readonly VisualElement _picture;
        private readonly Label _name;
        private readonly Label _description;
        private readonly Label _water;
        private readonly Label _rod;
        private readonly Label _rarity;
        private readonly Label _price;
        private readonly Label _space;
        private readonly Label _caught;
        private readonly Label _quality;
        private readonly Label _colour;
        private readonly FishPreview _preview = new FishPreview("FishdexRig", RigPosition);
        private int _chosen;

        internal FishdexView(VisualElement root, PlayerFishBucket bucket)
        {
            _bucket = bucket;
            _title = root.Q<Label>("dexTitle");
            VisualElement host = root.Q("dexList");
            host.Clear();
            _list = new RowList(host, "View", "No fish live here.");
            _list.Clicked += Choose;
            _picture = root.Q("dexPicture");
            _picture.style.backgroundImage = Background.FromRenderTexture(_preview.Texture);
            _name = root.Q<Label>("dexName");
            _description = root.Q<Label>("dexDescription");
            VisualElement details = root.Q("dexDetails");
            details.Clear();
            _water = AddFact(details, "Water");
            _rod = AddFact(details, "Rod");
            _rarity = AddFact(details, "Rarity");
            _price = AddFact(details, "Price at 1×");
            _space = AddFact(details, "Tank space");
            _caught = AddFact(details, "Caught");
            _quality = AddFact(details, "Best quality");
            _colour = AddFact(details, "Rare colour");
        }

        /// Fills the list and shows the species last chosen.
        internal void Show()
        {
            int caught = 0;
            _list.Begin();
            for (int i = 0; i < _bucket.Config.Fish.Count; i++)
            {
                FishSO species = _bucket.Config.Fish[i];
                bool known = _bucket.TryGetDexEntry(species, out _);
                caught += known ? 1 : 0;
                _list.Add($"{i + 1:00}   {(known ? species.DisplayName : Unknown)}");
            }

            _list.End();
            _title.text = $"Caught {caught} of {_bucket.Config.Fish.Count}";
            Choose(_chosen);
            _list.Select(_chosen);
        }

        internal void Tick()
        {
            _preview.Tick(Time.deltaTime);
        }

        /// Stops drawing the fish, while the tab is out of sight.
        internal void Hide()
        {
            _preview.Active = false;
        }

        internal void Dispose()
        {
            _list.Clicked -= Choose;
            _preview.Dispose();
        }

        private void Choose(int index)
        {
            if (index < 0 || index >= _bucket.Config.Fish.Count) return;

            _chosen = index;
            FishSO species = _bucket.Config.Fish[index];
            bool known = _bucket.TryGetDexEntry(species, out FishdexEntry entry);
            _preview.Show(species, false);
            // A shape and nothing more until it has been caught.
            _picture.style.unityBackgroundImageTintColor = known ? Color.white : Color.black;
            _name.text = known ? species.DisplayName : Unknown;
            _description.text = known ? species.Description : "Catch one to learn more about it.";

            _water.text = species.Water.ToString();
            _rod.text = Fishdex.RodNeeded(species.Rarity, species.MaxRodLevel,
                _bucket.UpgradeCatalog.Find(UpgradeKind.FishingRod).Tiers);
            SetFact(_rarity, known ? species.Rarity.ToString() : null);
            SetFact(_price, known ? Money.Format(Price(species)) : null);
            SetFact(_space, known ? species.TankSpace.ToString() : null);
            SetFact(_caught, known ? entry.Caught.ToString() : null);
            SetFact(_quality, known ? $"{entry.Best:0.00}×" : null);
            SetFact(_colour, known ? (entry.Rare ? "Caught" : "Not yet") : null);
        }

        private static Label AddFact(VisualElement details, string caption)
        {
            var row = new VisualElement();
            row.AddToClassList("dex__fact");
            var label = new Label(caption);
            label.AddToClassList("dex__caption");
            var value = new Label();
            value.AddToClassList("dex__value");
            row.Add(label);
            row.Add(value);
            details.Add(row);
            return value;
        }

        private static void SetFact(Label label, string value)
        {
            label.parent.EnableInClassList("hidden", value == null);
            label.text = value;
        }

        // The shop's own price, where there is a shop.
        private static int Price(FishSO species)
        {
            PriceList prices = Object.FindAnyObjectByType<PriceList>();
            return prices != null ? prices.Get(species) : species.DefaultPrice;
        }
    }
}
