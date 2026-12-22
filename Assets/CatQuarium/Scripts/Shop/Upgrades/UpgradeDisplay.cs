using CatQuarium.Player.Interaction;
using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Shop.Upgrades
{
    /// <summary>
    /// A personal upgrade on display in a shop. It offers whoever looks at it the next tier they do not own, so two
    /// players can see different offers. Buying goes through the player's own upgrades, so this needs no network object.
    /// </summary>
    public class UpgradeDisplay : MonoBehaviour, IInteractable
    {
        [SerializeField] private UpgradeCatalogSO catalog;
        [Tooltip("What it sells. Personal upgrades only.")]
        [SerializeField] private UpgradeKind kind;

        private PlayerInteractor _lookedAtBy;
        private PlayerUpgrades _upgrades;
        private BusinessAccount _account;
        private UpgradeTrack _track;
        private string _prompt;
        private int _shownLevel;
        private int _shownBalance;

        public UpgradeKind Kind => kind;

        public string GetPrompt(PlayerInteractor who)
        {
            if (!who.Hands.IsFree || !Remember(who)) return null;

            int level = _upgrades.Level(kind);
            int balance = _account.Balance;
            if (_prompt == null || level != _shownLevel || balance != _shownBalance)
            {
                _shownLevel = level;
                _shownBalance = balance;
                _prompt = Prompt(_track, level, balance);
            }

            return _prompt;
        }

        public void Interact(PlayerInteractor who)
        {
            if (!Remember(who)) return;

            int level = _upgrades.Level(kind);
            if (level < _track.Tiers.Count && Refusal(_track, level, _account.Balance) == null)
            {
                _upgrades.RequestBuy(kind, level + 1);
            }
        }

        /// <summary>
        /// What a display says to a player.
        /// </summary>
        /// <param name="level">Tiers of the track the player owns.</param>
        /// <param name="balance">Cents held.</param>
        public static string Prompt(UpgradeTrack track, int level, int balance)
        {
            if (level >= track.Tiers.Count) return $"{track.Title}: sold out";

            UpgradeTier next = track.Tiers[level];
            string price = Money.Format(next.Price);
            string refusal = Refusal(track, level, balance);
            string offer = refusal == null
                ? $"{{Interact}}: buy {next.Name} for {price}"
                : $"{next.Name}  {price}: {refusal}";
            return $"{offer}\n{next.Description}";
        }

        private static string Refusal(UpgradeTrack track, int level, int balance)
        {
            return UpgradeCatalogSO.Refusal(level, level + 1, track.Tiers[level].Price, balance);
        }

        // The prompt is read every frame, so the lookups are kept. False until there is an account to pay from.
        private bool Remember(PlayerInteractor who)
        {
            if (who != _lookedAtBy)
            {
                _lookedAtBy = who;
                _upgrades = who.Player.GetComponent<PlayerUpgrades>();
                _track = catalog.Find(kind);
                _prompt = null;
            }

            if (_account == null)
            {
                _account = FindAnyObjectByType<BusinessAccount>();
            }

            return _account != null;
        }

        private void OnValidate()
        {
            if (catalog == null || catalog.Find(kind)?.Scope != UpgradeScope.Personal)
            {
                Debug.LogError($"{name}: needs the upgrade catalog and a personal upgrade to sell.", this);
            }
        }
    }
}
