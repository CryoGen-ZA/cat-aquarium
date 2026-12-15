using System;
using System.Collections.Generic;
using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Core.Save
{
    // Plain data for JsonUtility, which writes public fields. Assets are referred to by name, so reordering a catalog
    // does not scramble a save.

    /// Everything one save holds.
    [Serializable]
    public class SaveData
    {
        /// Raise when a change would stop older saves loading correctly.
        public const int CurrentVersion = 3;
        /// Marks a save with no money in it. No balance can be this low.
        public const int NoFins = int.MinValue;
        /// Marks a save from before the shop had a reputation.
        public const float NoReputation = -1f;

        public int version;
        public string savedAtUtc;
        public int day = 1;
        public float elapsed;
        /// The business's money in cents, negative for a debt, or <see cref="NoFins"/> in a save from before money.
        public int fins = NoFins;
        /// Cents of electricity used so far in the day, still to be billed.
        public float usedElectricity;
        /// Cents of water used so far in the day, still to be billed.
        public float usedWater;
        public bool shopOpen;
        public float reputation = NoReputation;
        /// The shop's upgrade levels, indexed by <see cref="Shop.Upgrades.UpgradeKind"/>.
        public List<int> upgrades = new List<int>();
        public List<SavedPlaceable> placed = new List<SavedPlaceable>();
        public List<SavedCrate> crates = new List<SavedCrate>();
        public SavedDelivery delivery = new SavedDelivery();
        public SavedFishRequest fishRequest = new SavedFishRequest();
        public List<SavedBucket> buckets = new List<SavedBucket>();
        public List<SavedPrice> prices = new List<SavedPrice>();
        public List<SavedDirt> dirt = new List<SavedDirt>();
        public List<SavedBreedingTank> breeding = new List<SavedBreedingTank>();
        public SavedHiring hiring = new SavedHiring();
        /// Products customers had taken but not paid for, to go back on the shelves.
        public List<string> unpaidProducts = new List<string>();
        /// Fish customers had been handed but not paid for.
        public List<SavedFish> unpaidFish = new List<SavedFish>();

        /// Brings a save written by an older version up to date.
        public void Upgrade()
        {
            // Version 1 counted money in whole Fins.
            if (version < 2)
            {
                if (fins > 0)
                {
                    fins = Money.FromFins(fins);
                }

                foreach (SavedPrice price in prices)
                {
                    price.price = Money.FromFins(price.price);
                }
            }

            version = CurrentVersion;
        }
    }

    /// Something standing on the shop floor, with what it holds.
    [Serializable]
    public class SavedDirt
    {
        public Vector3 position;
        public float yaw;
        public int amount;
    }

    [Serializable]
    public class SavedPlaceable
    {
        public string item;
        public Vector3 position;
        public float yaw;
        public List<SavedSpot> stock = new List<SavedSpot>();
        public List<SavedTank> tanks = new List<SavedTank>();
        /// Filled only for a display tank.
        public SavedAquascape aquascape = new SavedAquascape();
    }

    /// A display tank's contents.
    [Serializable]
    public class SavedAquascape
    {
        public string substrate;
        public string light;
        /// The ground's grid of heights.
        public byte[] heights;
        /// The moss and grass painted on it, on the same grid. Missing from older saves.
        public byte[] paint;
        public List<SavedPiece> pieces = new List<SavedPiece>();
        public float dirt;
        public List<SavedFish> fish = new List<SavedFish>();
        public SavedFeeding feeding = new SavedFeeding();
    }

    /// A rock or plant in a display tank.
    [Serializable]
    public class SavedPiece
    {
        public string item;
        public Vector2 position;
        /// Only read from saves made before pieces could be tipped.
        public float yaw;
        public Quaternion rotation;
        public float size;
        public int variant;

        /// Which way it was turned.
        public Quaternion Facing()
        {
            return Aquatics.Tanks.AquaPiece.IsRotation(rotation) ? rotation : Quaternion.Euler(0f, yaw, 0f);
        }
    }

    /// Products in one spot of a product shelf.
    [Serializable]
    public class SavedSpot
    {
        public int spot;
        public string product;
        public int count;
    }

    /// A tank in one slot of a tank shelf.
    [Serializable]
    public class SavedTank
    {
        public int slot;
        public string item;
        public float dirt;
        public List<SavedFish> fish = new List<SavedFish>();
        public SavedFeeding feeding = new SavedFeeding();
    }

    /// When a tank was last fed. Missing from older saves, which leave it unfed and unsettled.
    [Serializable]
    public class SavedFeeding
    {
        /// The feeding window it was last fed in.
        public int fedKey = -1;
        /// The first feeding window not yet counted as missed.
        public int settled = -1;
    }

    /// A tank in one spot of the breeding room.
    [Serializable]
    public class SavedBreedingTank
    {
        public int spot;
        public float dirt;
        public List<SavedFish> fish = new List<SavedFish>();
        public SavedFeeding feeding = new SavedFeeding();
    }

    /// The job listing, applicant or hired worker.
    [Serializable]
    public class SavedHiring
    {
        /// A <see cref="Shop.Staff.HiringStage"/>.
        public int stage;
        public string name;
        public string message;
        public int wage;
        public int startDay;
        /// Seconds until someone replies to the listing.
        public float replyIn;
    }

    [Serializable]
    public class SavedFish
    {
        public string species;
        public float baseQuality;
        public float condition;
        public float conditionLost;
        public bool mutated;
    }

    /// A price the players set for a product or species.
    [Serializable]
    public class SavedPrice
    {
        public string item;
        public int price;
    }

    /// Stock ordered and not yet unloaded. Missing from older saves, which have none.
    [Serializable]
    public class SavedDelivery
    {
        /// Products ordered whose crates have not reached the yard, by asset name.
        public List<string> pending = new List<string>();
        /// A truck was in the yard. The crates on it are saved with the others.
        public bool truckParked;
    }

    /// The fish a collector in town is waiting for. Missing from older saves, which start with a new request.
    [Serializable]
    public class SavedFishRequest
    {
        /// Whether this save has a record of the request at all.
        public bool recorded;
        /// The species asked for, by asset name, or empty when nothing is being asked for.
        public string fish;
        public int dueDay;
        /// The first day a new request may be asked.
        public int nextOffer;
    }

    [Serializable]
    public class SavedCrate
    {
        public string product;
        public int count;
        public Vector3 position;
        public float yaw;
        /// Being carried, so its position is not somewhere it can rest.
        public bool held;
    }

    /// One player's caught fish, personal upgrades and Fishdex.
    [Serializable]
    public class SavedBucket
    {
        public string player;
        public List<SavedFish> fish = new List<SavedFish>();
        public List<SavedDexEntry> fishdex = new List<SavedDexEntry>();
        /// This player's upgrade levels, indexed by <see cref="Shop.Upgrades.UpgradeKind"/>.
        public List<int> upgrades = new List<int>();
    }
    /// A species a player has caught, for their Fishdex.
    [Serializable]
    public class SavedDexEntry
    {
        public string species;
        public int caught;
        public float best;
        public bool rare;
    }
}
