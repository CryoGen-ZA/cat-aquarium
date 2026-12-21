using System;
using System.Collections.Generic;
using System.IO;
using CatQuarium.Aquatics.Breeding;
using CatQuarium.Environment.Npc;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Cleaning;
using CatQuarium.Shop.Customers;
using CatQuarium.Environment.Day;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop;
using CatQuarium.Core.Events;
using CatQuarium.Core.Net;
using CatQuarium.Shop.Expenses;
using CatQuarium.Shop.Staff;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Shop.Reputation;
using CatQuarium.Shop.Stock;
using CatQuarium.Aquatics.Tanks;
using CatQuarium.Shop.Upgrades;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatQuarium.Core.Save
{
    /// <summary>
    /// The host's saving and loading. Lives on the NetworkManager. Nothing happens unless a slot is chosen before
    /// hosting; the game then saves when a day ends and when the game closes. Whatever stops the server must call
    /// <see cref="Save"/> first.
    /// </summary>
    public class GameSave : MonoBehaviour
    {
        [SerializeField] private BuildCatalogSO catalog;
        [SerializeField] private ProductCatalogSO products;
        [SerializeField] private FishingSO fishing;

        private NetworkManager _network;
        private FishBucketStore _buckets;
        private SaveStore _store;
        private DayCycle _cycle;
        private BusinessAccount _account;
        private ShopSign _sign;
        private SaveData _loading;
        private int _slot;
        private int _day;
        // Set once the world matches the save. Writing before then would wipe it.
        private bool _ready;
        private bool _backedUp;

        public SaveStore Store =>
            _store ??= new SaveStore(Path.Combine(Application.persistentDataPath, "saves"));

        // Start, because the NetworkManager creates its server manager in Awake.
        private void Start()
        {
            _network = GetComponent<NetworkManager>();
            _buckets = GetComponent<FishBucketStore>();
            _network.ServerManager.OnServerConnectionState += OnServerConnectionState;
        }

        private void OnEnable()
        {
            EventBus<DayPhaseChanged>.Subscribe(OnPhaseChanged);
        }

        private void Update()
        {
            if (_slot == 0 || _ready || !_network.ServerManager.Started) return;

            // The scene's networked objects appear a little after the server starts.
            if (_cycle == null)
            {
                _cycle = FindAnyObjectByType<DayCycle>();
            }

            if (_account == null)
            {
                _account = FindAnyObjectByType<BusinessAccount>();
            }

            if (_sign == null)
            {
                _sign = FindAnyObjectByType<ShopSign>();
            }

            if (!IsWorldUp()) return;

            if (_loading != null)
            {
                Restore(_loading);
                _loading = null;
            }

            _day = _cycle.Clock.day;
            _ready = true;
        }

        private void OnDisable()
        {
            EventBus<DayPhaseChanged>.Unsubscribe(OnPhaseChanged);
        }

        private void OnApplicationQuit()
        {
            Save();
            // What follows tears the world down, which must not be saved over this.
            _ready = false;
        }

        private void OnDestroy()
        {
            if (_network != null && _network.ServerManager != null)
            {
                _network.ServerManager.OnServerConnectionState -= OnServerConnectionState;
            }
        }

        /// <summary>
        /// Picks the slot the next hosted game uses. Call before starting the server.
        /// </summary>
        /// <param name="slot">Numbered from 1.</param>
        /// <param name="newGame">Start afresh, replacing whatever the slot holds at the first save.</param>
        /// <param name="hostId">
        /// The host's id for this game when the transport names players, so the host's fish saved under this
        /// machine's local id are theirs again. Null in local play.
        /// </param>
        /// <returns>False if there is no readable save to continue.</returns>
        public bool TryChoose(int slot, bool newGame, string hostId = null)
        {
            Cancel();
            SaveData data = null;
            if (!newGame && Store.Read(slot, out data) != SlotState.Used) return false;

            _slot = slot;
            _loading = data;
            _buckets.Clear();
            if (data != null)
            {
                // Before anyone joins, so each player is handed their fish as they arrive.
                foreach (SavedBucket bucket in data.buckets)
                {
                    _buckets.Keep(bucket.player, ToCatches(bucket.fish), bucket.upgrades, ToDex(bucket.fishdex));
                }

                if (hostId != null)
                {
                    _buckets.Rename(PlayerIdentity.Local, hostId);
                }
            }

            return true;
        }

        /// Forgets the chosen slot without saving.
        public void Cancel()
        {
            _slot = 0;
            _loading = null;
            _cycle = null;
            _account = null;
            _sign = null;
            _ready = false;
            _backedUp = false;
        }

        /// Writes the game to the chosen slot, if one is loaded.
        public void Save()
        {
            if (!_ready || !IsWorldUp()) return;

            SaveData data = Capture();
            try
            {
                Store.Write(_slot, data, !_backedUp);
                _backedUp = true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogError($"Could not save to {Store.PathOf(_slot)}: {exception.Message}", this);
            }
        }

        private bool IsWorldUp()
        {
            return _cycle != null && _cycle.IsSpawned && _account != null && _account.IsSpawned
                && _sign != null && _sign.IsSpawned;
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Stopping)
            {
                // The world is already being removed, so it must not be saved from here on.
                _ready = false;
            }
            else if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                Cancel();
            }
        }

        private void OnPhaseChanged(DayPhaseChanged time)
        {
            if (!_ready || time.Day <= _day) return;

            _day = time.Day;
            Save();
        }

        private SaveData Capture()
        {
            (int day, float elapsed) = _cycle.Clock;
            SaveData data = new SaveData { day = day, elapsed = elapsed, fins = _account.Balance,
                shopOpen = _sign.IsOpen };
            (data.usedElectricity, data.usedWater) = _account.GetComponent<ShopBills>().Metered;
            foreach (KeyValuePair<string, int> price in _account.GetComponent<PriceList>().Chosen)
            {
                data.prices.Add(new SavedPrice { item = price.Key, price = price.Value });
            }

            BusinessUpgrades upgrades = _account.GetComponent<BusinessUpgrades>();
            for (int i = 0; i < UpgradeCatalogSO.KindCount; i++)
            {
                data.upgrades.Add(upgrades.Level((UpgradeKind)i));
            }

            if (_account.TryGetComponent(out ShopReputation reputation))
            {
                data.reputation = reputation.Value;
            }

            CaptureUnpaid(data);
            CaptureDirt(data);
            CaptureBreeding(data);
            CaptureHiring(data);
            foreach (PlacedItem placed in FindObjectsByType<PlacedItem>())
            {
                // Tanks are saved with the shelf they stand on.
                if (placed.Item.GoesInShelfSlot || !IsLive(placed)) continue;

                data.placed.Add(Capture(placed));
            }

            foreach (StockCrate crate in FindObjectsByType<StockCrate>())
            {
                // A delivery parcel belongs to a job, and jobs are not saved.
                if (!crate.IsSpawned || crate.IsParcel) continue;

                data.crates.Add(new SavedCrate
                {
                    // An empty crate has no product: it is saved with an empty name.
                    product = crate.IsEmpty ? string.Empty : crate.Product.name,
                    count = crate.Contents.Count,
                    position = crate.transform.position,
                    yaw = crate.transform.eulerAngles.y,
                    held = crate.IsHeld
                });
            }

            StockDelivery delivery = FindAnyObjectByType<StockDelivery>();
            if (delivery != null && delivery.IsSpawned)
            {
                (List<int> pending, bool parked) = delivery.Snapshot();
                data.delivery.truckParked = parked;
                foreach (int product in pending)
                {
                    data.delivery.pending.Add(products.Products[product].name);
                }
            }

            FishRequestLedger requester = FindAnyObjectByType<FishRequestLedger>();
            if (requester != null && requester.IsSpawned)
            {
                (string species, int dueDay, int nextOffer) = requester.Snapshot();
                data.fishRequest = new SavedFishRequest
                {
                    recorded = true, fish = species, dueDay = dueDay, nextOffer = nextOffer
                };
            }

            foreach ((string player, IReadOnlyList<FishCatch> fish, int[] levels, Fishdex dex) in _buckets.All())
            {
                data.buckets.Add(new SavedBucket
                {
                    player = player, fish = ToSaved(fish), upgrades = new List<int>(levels), fishdex = ToSaved(dex)
                });
            }

            return data;
        }

        private static void CaptureDirt(SaveData data)
        {
            ShopDirt dirt = FindAnyObjectByType<ShopDirt>();
            if (dirt == null) return;

            for (int i = 0; i < dirt.SpotCount; i++)
            {
                DirtSpotData spot = dirt.GetSpot(i);
                data.dirt.Add(new SavedDirt { position = spot.Position, yaw = spot.Yaw, amount = spot.Amount });
            }
        }

        private static void RestoreDirt(SaveData data)
        {
            ShopDirt dirt = FindAnyObjectByType<ShopDirt>();
            if (dirt == null) return;

            foreach (SavedDirt saved in data.dirt)
            {
                dirt.Restore(saved.position, saved.yaw, saved.amount);
            }
        }

        private void CaptureHiring(SaveData data)
        {
            if (!_account.TryGetComponent(out ShopHiring hiring)) return;

            HiringState state = hiring.State;
            data.hiring = new SavedHiring
            {
                stage = (int)state.Stage, name = state.Name, message = state.Message, wage = state.Wage,
                startDay = state.StartDay, replyIn = hiring.ReplyIn
            };
        }

        private void RestoreHiring(SaveData data)
        {
            SavedHiring saved = data.hiring;
            if (saved == null || !_account.TryGetComponent(out ShopHiring hiring)) return;
            if (!Enum.IsDefined(typeof(HiringStage), (byte)saved.stage)) return;

            hiring.Restore(new HiringState
            {
                Stage = (HiringStage)saved.stage, Name = saved.name, Message = saved.message, Wage = saved.wage,
                StartDay = saved.startDay
            }, saved.replyIn);
        }

        private static void CaptureBreeding(SaveData data)
        {
            BreedingRoom room = FindAnyObjectByType<BreedingRoom>();
            if (room == null) return;

            for (int i = 0; i < room.SpotCount; i++)
            {
                BreedingTank breeding = room.TankAt(i);
                if (breeding == null) continue;

                FishTank tank = breeding.Tank;
                data.breeding.Add(new SavedBreedingTank
                {
                    spot = i, dirt = tank.Dirt, fish = ToSaved(tank.Contents), feeding = ToSaved(tank)
                });
            }
        }

        // After the upgrades, which decide which tanks the room has.
        private void RestoreBreeding(SaveData data, BusinessUpgrades upgrades)
        {
            BreedingRoom room = FindAnyObjectByType<BreedingRoom>();
            if (room == null) return;

            room.Open(upgrades);
            foreach (SavedBreedingTank saved in data.breeding)
            {
                BreedingTank breeding = room.TankAt(saved.spot);
                if (breeding == null)
                {
                    Debug.LogWarning($"The breeding room has no tank in saved spot {saved.spot}.", this);
                    continue;
                }

                Restore(breeding.Tank, saved.dirt, saved.fish, saved.feeding);
            }
        }

        private SavedPlaceable Capture(PlacedItem placed)
        {
            SavedPlaceable saved = new SavedPlaceable
            {
                item = placed.Item.name,
                position = placed.transform.position,
                yaw = placed.transform.eulerAngles.y
            };

            if (placed.TryGetComponent(out ProductShelf shelf))
            {
                for (int i = 0; i < shelf.SpotCount; i++)
                {
                    SpotStock stock = shelf.GetStock(i);
                    if (stock.IsEmpty) continue;

                    saved.stock.Add(new SavedSpot
                    {
                        spot = i, product = products.Products[stock.Product].name, count = stock.Count
                    });
                }
            }

            if (placed.TryGetComponent(out Aquascape aquascape))
            {
                saved.aquascape = Capture(aquascape);
            }

            if (placed.TryGetComponent(out TankShelf tankShelf))
            {
                for (int i = 0; i < tankShelf.SlotCount; i++)
                {
                    NetworkObject item = tankShelf.GetItem(i);
                    if (item == null || !item.TryGetComponent(out FishTank tank)) continue;

                    saved.tanks.Add(new SavedTank
                    {
                        slot = i, item = tank.Tank.name, dirt = tank.Dirt, fish = ToSaved(tank.Contents),
                        feeding = ToSaved(tank)
                    });
                }
            }

            return saved;
        }

        private static SavedAquascape Capture(Aquascape aquascape)
        {
            AquascapeCatalogSO choices = aquascape.Catalog;
            FishTank tank = aquascape.GetComponent<FishTank>();
            SavedAquascape saved = new SavedAquascape
            {
                substrate = choices.Substrates[aquascape.Substrate].id,
                light = choices.Lights[aquascape.Lamp].id,
                heights = aquascape.Field.ToArray(),
                paint = aquascape.Cover.ToArray(),
                dirt = tank.Dirt,
                fish = ToSaved(tank.Contents),
                feeding = ToSaved(tank)
            };

            for (int i = 0; i < aquascape.PieceCount; i++)
            {
                AquaPiece piece = aquascape.GetPiece(i);
                saved.pieces.Add(new SavedPiece
                {
                    item = choices.Pieces[piece.Item].id, variant = piece.Variant,
                    position = new Vector2(piece.X, piece.Z), rotation = piece.Rotation, size = piece.Size
                });
            }

            return saved;
        }

        private void Restore(SavedAquascape saved, Aquascape aquascape)
        {
            // A tank placed before it could be decorated has nothing saved.
            if (saved == null || string.IsNullOrEmpty(saved.substrate)) return;

            AquascapeCatalogSO choices = aquascape.Catalog;
            aquascape.Restore(choices.IndexOfSubstrate(saved.substrate), choices.IndexOfLight(saved.light),
                saved.heights, saved.paint);
            foreach (SavedPiece piece in saved.pieces)
            {
                int item = choices.IndexOfPiece(piece.item);
                if (!aquascape.TryAddPiece(item, piece.variant, piece.position, piece.Facing(), piece.size))
                {
                    Debug.LogWarning($"A saved '{piece.item}' could not go back in its display tank.", this);
                }
            }

            Restore(aquascape.GetComponent<FishTank>(), saved.dirt, saved.fish, saved.feeding);
        }

        private static SavedFeeding ToSaved(FishTank tank)
        {
            return new SavedFeeding { fedKey = tank.FedKey, settled = tank.Settled };
        }

        private void Restore(FishTank tank, float dirt, List<SavedFish> fish, SavedFeeding feeding)
        {
            tank.RestoreDirt(dirt);
            // A save from before feeding has none, and a tank in it counts from the moment it loads.
            if (feeding != null)
            {
                tank.RestoreFeeding(feeding.fedKey, feeding.settled);
            }

            foreach (FishCatch fishCatch in ToCatches(fish))
            {
                if (!tank.TryAdd(fishCatch))
                {
                    Debug.LogWarning($"A saved {fishCatch.Species.name} no longer fits its tank.", this);
                }
            }
        }

        private void Restore(SaveData data)
        {
            _cycle.Restore(data.day, data.elapsed);
            // After the clock: the shop is open for a particular day.
            _sign.Restore(data.shopOpen);
            if (data.fins != SaveData.NoFins)
            {
                _account.Restore(data.fins);
            }

            if (data.reputation >= 0f && _account.TryGetComponent(out ShopReputation reputation))
            {
                reputation.Restore(data.reputation);
            }

            // After the clock, which the meter carries on from.
            _account.GetComponent<ShopBills>().Restore(data.usedElectricity, data.usedWater);
            RestoreHiring(data);

            // Before the shelves, so that the rooms they stand in are open.
            BusinessUpgrades upgrades = _account.GetComponent<BusinessUpgrades>();
            for (int i = 0; i < data.upgrades.Count && i < UpgradeCatalogSO.KindCount; i++)
            {
                upgrades.SetLevel((UpgradeKind)i, data.upgrades[i]);
            }

            RestoreBreeding(data, upgrades);

            PriceList prices = _account.GetComponent<PriceList>();
            foreach (SavedPrice price in data.prices)
            {
                prices.Restore(price.item, price.price);
            }

            foreach (SavedPlaceable saved in data.placed)
            {
                Restore(saved);
            }

            RestoreUnpaid(data);
            RestoreDirt(data);

            // Carried crates last, so they take delivery spots that resting ones have left free.
            DeliveryArea delivery = FindAnyObjectByType<DeliveryArea>();
            foreach (bool held in new[] { false, true })
            {
                foreach (SavedCrate crate in data.crates)
                {
                    if (crate.held == held)
                    {
                        Restore(crate, delivery);
                    }
                }
            }

            // The truck last: if it was parked, it should find the crates on its bed.
            StockDelivery stock = FindAnyObjectByType<StockDelivery>();
            if (stock != null && data.delivery != null)
            {
                List<int> pending = new List<int>();
                foreach (string name in data.delivery.pending)
                {
                    if (TryFind(products.Products, name, out int product))
                    {
                        pending.Add(product);
                    }
                }

                stock.Restore(pending, data.delivery.truckParked);
            }

            FishRequestLedger requester = FindAnyObjectByType<FishRequestLedger>();
            if (requester != null && data.fishRequest != null && data.fishRequest.recorded)
            {
                requester.Restore(data.fishRequest.fish, data.fishRequest.dueDay, data.fishRequest.nextOffer);
            }
        }

        // A customer's visit is not saved, so what it had not paid for counts as still in the shop.
        private void CaptureUnpaid(SaveData data)
        {
            foreach (Customer customer in FindObjectsByType<Customer>())
            {
                for (int i = 0; customer.IsSpawned && i < customer.GoodsCount; i++)
                {
                    Goods goods = customer.GetGoods(i);
                    if (goods.IsFish)
                    {
                        data.unpaidFish.AddRange(ToSaved(new[] { goods.Fish.ToCatch(fishing) }));
                    }
                    else
                    {
                        data.unpaidProducts.Add(products.Products[goods.Item].name);
                    }
                }
            }
        }

        // After the shelves and tanks are back, to have somewhere to put these.
        private void RestoreUnpaid(SaveData data)
        {
            foreach (string saved in data.unpaidProducts)
            {
                if (TryFind(products.Products, saved, out int product) && !ShopWares.Return(product, products))
                {
                    Debug.LogWarning($"No shelf has room for an unsold {saved}.", this);
                }
            }

            foreach (FishCatch fishCatch in ToCatches(data.unpaidFish))
            {
                if (!ShopWares.Return(fishCatch))
                {
                    Debug.LogWarning($"No tank has room for an unsold {fishCatch.Species.name}.", this);
                }
            }
        }

        private void Restore(SavedPlaceable saved)
        {
            if (!TryFind(catalog.Items, saved.item, out int index)) return;

            NetworkObject placed = Spawn(catalog.Items[index].Prefab, saved.position,
                Quaternion.Euler(0f, saved.yaw, 0f));
            if (placed.TryGetComponent(out ProductShelf shelf))
            {
                foreach (SavedSpot spot in saved.stock)
                {
                    if (spot.spot < 0 || spot.spot >= shelf.SpotCount) continue;
                    if (!TryFind(products.Products, spot.product, out int product)) continue;

                    shelf.SetStock(spot.spot, new SpotStock(product, spot.count));
                }
            }

            if (placed.TryGetComponent(out Aquascape aquascape))
            {
                Restore(saved.aquascape, aquascape);
            }

            if (!placed.TryGetComponent(out TankShelf tankShelf)) return;

            foreach (SavedTank tank in saved.tanks)
            {
                if (tank.slot < 0 || tank.slot >= tankShelf.SlotCount || !tankShelf.IsFree(tank.slot)) continue;
                if (!TryFind(catalog.Items, tank.item, out int item)) continue;

                Transform slot = tankShelf.GetSlot(tank.slot);
                NetworkObject spawned = Spawn(catalog.Items[item].Prefab, slot.position, slot.rotation);
                tankShelf.Occupy(tank.slot, spawned.GetComponent<ShelfItem>());
                Restore(spawned.GetComponent<FishTank>(), tank.dirt, tank.fish, tank.feeding);
            }
        }

        private void Restore(SavedCrate saved, DeliveryArea delivery)
        {
            int product = 0;
            bool empty = string.IsNullOrEmpty(saved.product) || saved.count <= 0;
            if (!empty && !TryFind(products.Products, saved.product, out product)) return;

            Vector3 position = saved.position;
            Quaternion rotation = Quaternion.Euler(0f, saved.yaw, 0f);
            if (saved.held && delivery != null && delivery.TryFindFreeSpot(products.CrateSize, out Transform spot))
            {
                position = spot.position;
                rotation = spot.rotation;
            }

            Spawn(products.CratePrefab, position, rotation).GetComponent<StockCrate>()
                .SetContents(empty ? default : new SpotStock(product, saved.count));
        }

        private NetworkObject Spawn(NetworkObject prefab, Vector3 position, Quaternion rotation)
        {
            NetworkObject spawned = Instantiate(prefab, position, rotation);
            _network.ServerManager.Spawn(spawned);
            return spawned;
        }

        private static bool IsLive(PlacedItem placed)
        {
            return placed.TryGetComponent(out NetworkObject networked) && networked.IsSpawned;
        }

        // An asset renamed or removed since the save leaves its entries out.
        private bool TryFind<T>(IReadOnlyList<T> assets, string assetName, out int index) where T : Object
        {
            for (index = 0; index < assets.Count; index++)
            {
                if (assets[index].name == assetName) return true;
            }

            Debug.LogWarning($"The save refers to '{assetName}', which no longer exists.", this);
            return false;
        }

        private static List<SavedFish> ToSaved(IReadOnlyList<FishCatch> fish)
        {
            List<SavedFish> saved = new List<SavedFish>(fish.Count);
            foreach (FishCatch fishCatch in fish)
            {
                saved.Add(new SavedFish
                {
                    species = fishCatch.Species.name,
                    baseQuality = fishCatch.BaseQuality,
                    condition = fishCatch.Condition,
                    conditionLost = fishCatch.ConditionLost,
                    mutated = fishCatch.Mutated
                });
            }

            return saved;
        }

        private static List<SavedDexEntry> ToSaved(Fishdex dex)
        {
            List<SavedDexEntry> saved = new List<SavedDexEntry>(dex.Entries.Count);
            foreach (KeyValuePair<FishSO, FishdexEntry> entry in dex.Entries)
            {
                saved.Add(new SavedDexEntry
                {
                    species = entry.Key.name, caught = entry.Value.Caught, best = entry.Value.Best,
                    rare = entry.Value.Rare
                });
            }

            return saved;
        }

        private Fishdex ToDex(List<SavedDexEntry> saved)
        {
            Fishdex dex = new Fishdex();
            foreach (SavedDexEntry each in saved)
            {
                if (TryFind(fishing.Fish, each.species, out int species))
                {
                    dex.Add(fishing.Fish[species], new FishdexEntry(each.caught, each.best, each.rare));
                }
            }

            return dex;
        }

        private List<FishCatch> ToCatches(List<SavedFish> saved)
        {
            List<FishCatch> fish = new List<FishCatch>(saved.Count);
            foreach (SavedFish each in saved)
            {
                if (TryFind(fishing.Fish, each.species, out int species))
                {
                    fish.Add(new FishCatch(fishing.Fish[species], each.baseQuality, each.mutated, each.condition,
                        each.conditionLost));
                }
            }

            return fish;
        }
    }
}
