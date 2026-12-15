using System.Text;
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
        private readonly Label _details;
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
            _details = root.Q<Label>("dexDetails");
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

            StringBuilder details = new StringBuilder();
            details.AppendLine($"Water: {species.Water}");
            if (known)
            {
                details.AppendLine($"Rarity: {species.Rarity}");
            }

            string rod = Fishdex.RodNeeded(species.Rarity, species.MaxRodLevel,
                _bucket.UpgradeCatalog.Find(UpgradeKind.FishingRod).Tiers);
            details.Append($"Rod: {rod}");
            if (known)
            {
                details.AppendLine();
                details.AppendLine($"Sells for {Money.Format(Price(species))} at 1.00x");
                details.AppendLine($"Tank space: {species.TankSpace}");
                details.AppendLine($"Caught: {entry.Caught}");
                details.AppendLine($"Best quality: {entry.Best:0.00}x");
                details.Append($"Rare colour: {(entry.Rare ? "caught" : "not yet")}");
            }

            _details.text = details.ToString();
        }

        // The shop's own price, where there is a shop.
        private static int Price(FishSO species)
        {
            PriceList prices = Object.FindAnyObjectByType<PriceList>();
            return prices != null ? prices.Get(species) : species.DefaultPrice;
        }
    }
}
