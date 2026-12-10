using System;
using CatQuarium.Shop.Building;
using CatQuarium.Environment.Day;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Upgrades;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Expenses
{
    /// <summary>
    /// Meters the shop's electricity and water through the day, and takes them with the rent when it ends. A scene object
    /// beside the business's money.
    /// </summary>
    [RequireComponent(typeof(BusinessAccount), typeof(BusinessUpgrades))]
    public class ShopBills : NetworkBehaviour
    {
        private readonly SyncVar<int> _usedElectricity = new SyncVar<int>();
        private readonly SyncVar<int> _usedWater = new SyncVar<int>();

        private BusinessAccount _account;
        private BusinessUpgrades _upgrades;
        private DayCycle _cycle;
        // Host only.
        private Usage _usage;
        private float _meteredTo;

        /// Cents of electricity used so far today.
        public int UsedElectricity => _usedElectricity.Value;

        /// Cents of water used so far today.
        public int UsedWater => _usedWater.Value;

        /// How many hours a day is billed as.
        public int HoursPerDay => _account.Config.BilledHoursPerDay;

        private void Awake()
        {
            _account = GetComponent<BusinessAccount>();
            _upgrades = GetComponent<BusinessUpgrades>();
        }

        private void Update()
        {
            if (!IsServerStarted || !Connect()) return;

            Meter();
        }

        public override void OnStartServer()
        {
            SetUsage(default);
        }

        public override void OnStopNetwork()
        {
            if (_cycle != null)
            {
                _cycle.Ending -= Settle;
                _cycle = null;
            }
        }

        /// What the shop costs to run as it stands.
        public Charges Current()
        {
            Charges charges = new Charges();
            charges.Add(_account.Config.BaseRunningCosts);
            for (int i = 0; i < PlacedItem.All.Count; i++)
            {
                PlacedItem placed = PlacedItem.All[i];
                if (placed.IsInGame)
                {
                    charges.Add(placed.Item.RunningCosts);
                }
            }

            for (int i = 0; i < _upgrades.Catalog.Tracks.Count; i++)
            {
                UpgradeTrack track = _upgrades.Catalog.Tracks[i];
                if (track.Scope == UpgradeScope.Business)
                {
                    charges.Add(track, _upgrades.Level(track.Kind));
                }
            }

            return charges;
        }

        /// What will be due when the day ends, if nothing changes before then.
        public int ExpectedBill()
        {
            Charges rate = Current();
            Usage usage = new Usage(UsedElectricity, UsedWater);
            if (Connect())
            {
                usage.Add(rate, HoursBetween(_cycle.Clock.elapsed, _cycle.Length));
            }

            return usage.Bill(rate.Rent);
        }

        /// Sets today's usage to a saved one. Call after the clock has been restored. Host only.
        [Server]
        public void Restore(float electricity, float water)
        {
            if (!Connect()) return;

            // Metered from the loaded time on, as what came before is already counted.
            _meteredTo = _cycle.Clock.elapsed;
            SetUsage(new Usage(electricity, water));
        }

        /// Today's usage at full precision, for saving. Host only.
        public (float electricity, float water) Metered => ((float)_usage.Electricity, (float)_usage.Water);

        // The clock is another scene object, which may appear after this one.
        private bool Connect()
        {
            if (_cycle != null) return true;

            _cycle = FindAnyObjectByType<DayCycle>();
            if (_cycle == null) return false;

            _meteredTo = _cycle.Clock.elapsed;
            _cycle.Ending += Settle;
            return true;
        }

        private void Meter()
        {
            float now = _cycle.Clock.elapsed;
            if (now > _meteredTo)
            {
                Usage usage = _usage;
                usage.Add(Current(), HoursBetween(_meteredTo, now));
                SetUsage(usage);
            }

            _meteredTo = now;
        }

        // Raised by the clock on the host only.
        private void Settle()
        {
            Meter();
            Charges rate = Current();
            Usage usage = _usage;
            // Hours skipped by ending early are billed too, so a day always costs a day.
            usage.Add(rate, HoursBetween(_meteredTo, _cycle.Length));
            _account.Add(-usage.Bill(rate.Rent));
            SetUsage(default);
            _meteredTo = 0f;
        }

        private double HoursBetween(float from, float to)
        {
            return Math.Max(0f, to - from) * (double)HoursPerDay / _cycle.Length;
        }

        private void SetUsage(Usage usage)
        {
            _usage = usage;
            _usedElectricity.Value = (int)Math.Round(usage.Electricity);
            _usedWater.Value = (int)Math.Round(usage.Water);
        }
    }
}
