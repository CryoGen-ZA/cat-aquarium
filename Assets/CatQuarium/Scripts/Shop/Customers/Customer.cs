using System;
using System.Collections.Generic;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Cleaning;
using CatQuarium.Shop.Checkout;
using CatQuarium.Shop.Economy;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Player.Interaction;
using CatQuarium.Shop.Reputation;
using CatQuarium.Shop;
using CatQuarium.Shop.Stock;
using CatQuarium.Aquatics.Tanks;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;
using Action = System.Action;
using Random = UnityEngine.Random;

namespace CatQuarium.Shop.Customers
{
    /// <summary>
    /// One cat out shopping. Its behaviour graph decides what comes next, and calls the steps here to do it; the graph
    /// runs on the host only. Other machines see what it wants, holds and says.
    /// </summary>
    public class Customer : NetworkBehaviour, IInteractable
    {
        private const float ArrivalMargin = 0.15f;
        private const float StuckSpeed = 0.1f;
        private const float StuckSeconds = 6f;
        private const float SampleDistance = 1.5f;
        private const float UnloadSeconds = 0.4f;
        private const float PatienceSteps = 20f;

        [SerializeField] private CustomerSO config;
        [SerializeField] private ProductCatalogSO products;
        [SerializeField] private FishingSO fishing;
        [SerializeField] private BuildCatalogSO building;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private BehaviorGraphAgent brain;

        private readonly SyncList<Want> _wants = new SyncList<Want>();
        private readonly SyncList<Goods> _goods = new SyncList<Goods>();
        private readonly SyncVar<int> _current = new SyncVar<int>();
        private readonly SyncVar<CustomerStep> _step = new SyncVar<CustomerStep>();
        private readonly SyncVar<Remark> _remark = new SyncVar<Remark>();
        private readonly SyncVar<float> _patience = new SyncVar<float>();
        private readonly SyncVar<int> _cash = new SyncVar<int>();
        private readonly SyncVar<FishTank> _fishTank = new SyncVar<FishTank>();
        private readonly SyncVar<Till> _till = new SyncVar<Till>();
        private readonly SyncVar<bool> _grumbling = new SyncVar<bool>();

        private readonly List<Want> _wares = new List<Want>();
        private readonly List<Want> _chosen = new List<Want>();
        private readonly List<Want> _claimed = new List<Want>();
        private readonly System.Random _random = new System.Random(Guid.NewGuid().GetHashCode());

        private BuildArea _shop;
        private ShopSign _sign;
        private ShopDirt _dirt;
        private PriceList _prices;
        private CustomerSpawner _spawner;
        private ShopReputation _reputation;
        private NavMeshPath _path;

        private Transform _target;
        private float _stuckTime;
        private float _timer;
        private float _limit;
        private float _waited;
        private int _place;
        private bool _handedOver;
        private bool _paid;
        private bool _gone;
        // What the visit is rated by on the way out.
        private bool _cameIn;
        private bool _lostPatience;
        private bool _shortChanged;
        private bool _shutOut;
        private bool _rated;
        private string _prompt;

        /// Raised after anything other players can see changes.
        public event Action Changed;
        internal event Action<int, int> BagAccepted;

        internal CustomerSO Config => config;
        internal FishTank ServingTank => _fishTank.Value;
        internal int Tips { get; private set; }

        public int WantCount => _wants.Count;
        public int GoodsCount => _goods.Count;
        /// The want being seen to, or -1.
        public int CurrentWant => _current.Value;
        public CustomerStep Step => _step.Value;
        public Remark Remark => _remark.Value;
        /// From 1 (content) down to 0 (leaving). Only meaningful while waiting on someone.
        public float Patience => _patience.Value;
        /// The register it has gone to pay at, or null.
        public Till Till => _till.Value;
        /// Whether it found the floor dirty, which makes it less patient.
        public bool IsGrumbling => _grumbling.Value;
        /// While paying: whether the sale is complete and it is only still here until it walks off.
        public bool IsSettled => GoodsCount == 0;
        /// Cents held out in payment, or 0.
        public int Cash => _cash.Value;
        public bool IsWaiting => Step == CustomerStep.WaitingForFish || Step == CustomerStep.Queuing
            || Step == CustomerStep.Scanning || Step == CustomerStep.Paying;

        /// Cents rung up so far.
        public int Total
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _goods.Count; i++)
                {
                    if (_goods[i].Stage >= GoodsStage.Scanned)
                    {
                        total += _goods[i].Price;
                    }
                }

                return total;
            }
        }

        private void Awake()
        {
            _path = new NavMeshPath();
            _wants.OnChange += (operation, index, previous, next, asServer) => OnListChanged(operation);
            _goods.OnChange += (operation, index, previous, next, asServer) => OnListChanged(operation);
            _current.OnChange += (previous, next, asServer) => Notify();
            _step.OnChange += (previous, next, asServer) => Notify();
            _remark.OnChange += (previous, next, asServer) => Notify();
            _patience.OnChange += (previous, next, asServer) => Notify();
            _cash.OnChange += (previous, next, asServer) => Notify();
            _till.OnChange += (previous, next, asServer) => Notify();
            _grumbling.OnChange += (previous, next, asServer) => Notify();
        }

        private void Update()
        {
            if (!IsServerInitialized || _limit <= 0f) return;

            _waited += Time.deltaTime;
            _patience.Value = Mathf.Ceil(Mathf.Clamp01(1f - _waited / _limit) * PatienceSteps) / PatienceSteps;
        }

        // After the graph has had its turn, so it is not removed from under itself.
        private void LateUpdate()
        {
            if (_gone && IsServerInitialized)
            {
                _gone = false;
                Despawn();
            }
        }

        public override void OnStartNetwork()
        {
            _shop = FindAnyObjectByType<BuildArea>();
            _sign = FindAnyObjectByType<ShopSign>();
            _dirt = FindAnyObjectByType<ShopDirt>();
            _prices = FindAnyObjectByType<PriceList>();
            _spawner = FindAnyObjectByType<CustomerSpawner>();
            _reputation = FindAnyObjectByType<ShopReputation>();
        }

        public override void OnStartServer()
        {
            _current.Value = -1;
            Tips = 0;
            agent.enabled = true;
            agent.speed = config.WalkSpeed;
            // The back room is for staff.
            agent.areaMask &= ~(1 << NavMesh.GetAreaFromName("Staff"));
            // Unequal priorities, so two meeting head on do not both give way.
            agent.avoidancePriority = Random.Range(20, 60);
            brain.enabled = true;
        }

        public override void OnStopServer()
        {
            brain.enabled = false;
            agent.enabled = false;
            LeaveQueue();
        }

        public Want GetWant(int index)
        {
            return _wants[index];
        }

        public Goods GetGoods(int index)
        {
            return _goods[index];
        }

        public string NameOf(bool isFish, int item)
        {
            return isFish ? fishing.Fish[item].DisplayName : products.Products[item].DisplayName;
        }

        /// The fish being waited for, if it is waiting for one.
        public bool TryGetFishWanted(out FishSO species)
        {
            species = null;
            if (Step != CustomerStep.WaitingForFish || CurrentWant < 0 || CurrentWant >= _wants.Count) return false;

            Want want = _wants[CurrentWant];
            if (!want.IsFish || want.State != WantState.Pending) return false;
            species = fishing.Fish[want.Item];
            return true;
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (!TryGetFishWanted(out FishSO species)) return null;

            // Built when the wish changes, as this is read every frame.
            if (_prompt == null)
            {
                _prompt = _wants[CurrentWant].Preference == FishPreference.None
                    ? $"{{Interact}}: net and bag a {species.DisplayName}"
                    : "{Interact}: recommend a fish";
            }

            return _prompt;
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<HandOverPanel>().Open(this);
        }

        /// Completes a bag from the assigned tank or the serving player's bucket. Only the first bag counts.
        [ServerRpc(RequireOwnership = false)]
        public void RequestHandOver(int order, bool fromTank, int index, FishRecord expected, float fill,
            bool firstScoop, NetworkConnection sender = null)
        {
            if (_handedOver || !TryGetFishWanted(out FishSO reserved) || order != CurrentWant) return;
            if (!(fill > 0f && fill <= 1f) || expected.Species < 0 || expected.Species >= fishing.Fish.Count) return;
            NetworkObject player = sender?.FirstObject;
            if (player == null || !building.IsWithinReach(player.transform.position, transform.position)) return;

            Want want = _wants[order];
            FishSO species = fishing.Fish[expected.Species];
            if (!ShoppingRules.Accepts(want.Preference, reserved, species)) return;
            FishCatch fishCatch;
            if (fromTank)
            {
                FishTank tank = ServingTank;
                if (tank == null || !building.IsWithinReach(player.transform.position, tank.transform.position)) return;
                if (species != reserved && !CanSubstitute(expected.Species)) return;
                if (!tank.TryNet(index, expected, out fishCatch)) return;
            }
            else
            {
                if (!player.TryGetComponent(out PlayerFishBucket bucket)) return;
                if (species != reserved && RefusesPrice(species)) return;
                if (!bucket.TryRemove(index, expected, out fishCatch)) return;
            }

            int tip = ShoppingRules.Tip(config, want.Preference != FishPreference.None, fromTank && firstScoop, fill);
            Tips += tip;
            want.Item = expected.Species;
            _wants[order] = want;
            _goods.Add(new Goods
            {
                IsFish = true,
                Item = expected.Species,
                Price = fishCatch.SaleValue(_prices.Get(species)),
                Fish = FishRecord.From(fishCatch, fishing)
            });
            _handedOver = true;
            _remark.Value = Remark.Thanks;
            ConfirmBag(sender, order, tip);
        }

        [TargetRpc]
        private void ConfirmBag(NetworkConnection connection, int order, int tip)
        {
            BagAccepted?.Invoke(order, tip);
        }

        // Keep other shoppers' reservations and this cat's later orders intact.
        private bool CanSubstitute(int item)
        {
            ShopWares.List(_shop, agent, _path, fishing, _wares);
            ShoppingRules.RemoveClaimed(_wares, OthersWants());
            ShoppingRules.RemoveClaimed(_wares, _wants.Collection);
            foreach (Want ware in _wares)
            {
                if (ware.IsFish && ware.Item == item) return !RefusesPrice(fishing.Fish[item]);
            }

            _remark.Value = Remark.Reserved;
            return false;
        }

        /// Asks the host to scan an item on the counter, or bag one already scanned.
        [ServerRpc(RequireOwnership = false)]
        public void RequestRingUp(int index, GoodsStage from, NetworkConnection sender = null)
        {
            if (index < 0 || index >= _goods.Count || _goods[index].Stage != from) return;
            if (from != GoodsStage.OnCounter && from != GoodsStage.Scanned) return;
            NetworkObject player = sender?.FirstObject;
            if (player == null || Till == null) return;
            if (!building.IsWithinReach(player.transform.position, Till.transform.position)) return;

            SetStage(index, from + 1);
            Refill();
        }

        /// Told it has not been given enough change. Host only.
        [Server]
        public void Complain()
        {
            _remark.Value = Remark.NotEnoughChange;
            _shortChanged = true;
            _waited += config.ShortChangeSeconds;
        }

        /// Told the sale is complete. Host only.
        [Server]
        public void Settle()
        {
            _paid = true;
            _cash.Value = 0;
            _goods.Clear();
            _remark.Value = Remark.Thanks;
        }

        // The steps of a visit, called by the behaviour graph on the host.

        public Progress BeginEnter()
        {
            _step.Value = CustomerStep.Walking;
            return _sign.IsOpen && SetDestination(_shop.PointAt(new Vector2(0.5f, 0.85f)))
                ? Progress.Running
                : Progress.Failed;
        }

        public Progress TickEnter()
        {
            return _sign.IsOpen ? Walk() : Progress.Failed;
        }

        public Progress ChooseWants()
        {
            _cameIn = true;
            // Judged on coming in.
            _grumbling.Value = _dirt != null && _dirt.Level != DirtLevel.Clean;
            ShopWares.List(_shop, agent, _path, fishing, _wares);
            // The host chooses for one customer at a time, so two cannot claim the same thing at once.
            ShoppingRules.RemoveClaimed(_wares, OthersWants());
            int count = _random.Next(config.FewestWants, config.MostWants + 1);
            if (_reputation != null)
            {
                count = ReputationRules.ScaleWants(count, _reputation.Wants, _random.NextDouble(),
                    _reputation.Config.MostWants);
            }

            ShoppingRules.ChooseWants(_wares, count, _random, _chosen);
            _wants.Clear();
            foreach (Want want in _chosen)
            {
                Want request = want;
                if (want.IsFish && _random.NextDouble() < config.RecommendationChance)
                {
                    int trait = _random.Next(ShoppingRules.TraitCount);
                    request.Preference = ShoppingRules.PreferenceFor(fishing.Fish[want.Item], trait);
                }

                _wants.Add(request);
            }

            if (_chosen.Count > 0) return Progress.Done;

            _remark.Value = Remark.NothingForMe;
            return Progress.Failed;
        }

        /// Moves on to the next thing wanted. Fails when there is none, or the shop has closed.
        public Progress NextWant()
        {
            _prompt = null;
            _fishTank.Value = null;
            _current.Value = -1;
            if (!_sign.IsOpen)
            {
                _shutOut |= AnyPending();
                return Progress.Failed;
            }

            for (int i = 0; i < _wants.Count; i++)
            {
                if (_wants[i].State != WantState.Pending) continue;

                _current.Value = i;
                return Progress.Done;
            }

            return Progress.Failed;
        }

        public Progress WantsKind(bool fish)
        {
            return _current.Value >= 0 && _wants[_current.Value].IsFish == fish ? Progress.Done : Progress.Failed;
        }

        public Progress BeginGoToWant()
        {
            _step.Value = CustomerStep.Walking;
            Want want = _wants[_current.Value];
            if (TryFindWare(want, out _target, out Vector3 approach) && SetDestination(approach))
            {
                return Progress.Running;
            }

            _remark.Value = Remark.SoldOut;
            return Progress.Failed;
        }

        public Progress TickGoToWant()
        {
            Progress progress = Walk();
            if (progress == Progress.Done && _target != null)
            {
                Face(_target.position);
            }

            return progress;
        }

        public Progress BeginTake()
        {
            _timer = config.BrowseSeconds;
            _remark.Value = Remark.None;
            return Progress.Running;
        }

        public Progress TickTake()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return Progress.Running;

            Want want = _wants[_current.Value];
            ProductShelf shelf = _target != null ? _target.GetComponent<ProductShelf>() : null;
            for (int spot = 0; shelf != null && spot < shelf.SpotCount; spot++)
            {
                SpotStock stock = shelf.GetStock(spot);
                if (stock.IsEmpty || stock.Product != want.Item) continue;

                ProductSO product = products.Products[want.Item];
                if (RefusesPrice(product))
                {
                    Resolve(WantState.GivenUp);
                    return Progress.Done;
                }

                shelf.SetStock(spot, new SpotStock(stock.Product, stock.Count - 1));
                _goods.Add(new Goods { Item = want.Item, Price = _prices.Get(product) });
                Resolve(WantState.Got);
                return Progress.Done;
            }

            // Someone else got there first.
            _remark.Value = Remark.SoldOut;
            return Progress.Failed;
        }

        public Progress BeginWaitForFish()
        {
            _handedOver = false;
            _remark.Value = Remark.None;
            if (RefusesPrice(fishing.Fish[_wants[_current.Value].Item]))
            {
                Resolve(WantState.GivenUp);
                return Progress.Done;
            }

            _fishTank.Value = _target != null ? _target.GetComponent<FishTank>() : null;
            _step.Value = CustomerStep.WaitingForFish;
            Wait(config.FishPatience);
            return Progress.Running;
        }

        public Progress TickWaitForFish()
        {
            if (_handedOver)
            {
                StopWaiting();
                Resolve(WantState.Got);
                return Progress.Done;
            }

            if (_waited < _limit && _sign.IsOpen) return Progress.Running;

            if (_sign.IsOpen)
            {
                _lostPatience = true;
            }
            else
            {
                _shutOut = true;
            }

            StopWaiting();
            _remark.Value = Remark.WaitedTooLong;
            return Progress.Failed;
        }

        public Progress SkipWant()
        {
            if (_current.Value >= 0 && _wants[_current.Value].State == WantState.Pending)
            {
                Resolve(WantState.GivenUp);
            }

            return Progress.Done;
        }

        public Progress HasGoods()
        {
            DropPendingWants();
            return _goods.Count > 0 ? Progress.Done : Progress.Failed;
        }

        /// Joins the shortest queue. Fails if there is no register to be reached.
        public Progress BeginQueue()
        {
            Till chosen = null;
            foreach (Till till in FindObjectsByType<Till>())
            {
                if (!till.IsSpawned || (chosen != null && till.QueueLength >= chosen.QueueLength)) continue;
                if (!till.TryGetQueueSpot(0, _shop, out Vector3 front) || !CanReach(front)) continue;

                chosen = till;
            }

            if (chosen == null) return Progress.Failed;

            _till.Value = chosen;
            chosen.Join(this);
            _step.Value = CustomerStep.Queuing;
            _remark.Value = Remark.None;
            _place = -1;
            Wait(config.QueuePatience);
            return Progress.Running;
        }

        public Progress TickQueue()
        {
            if (_waited >= _limit) return RunOutOfPatience();

            int place = Till.PlaceOf(this);
            if (place != _place)
            {
                // Something may be in the way for now, so keep trying until patience runs out.
                if (!Till.TryGetQueueSpot(place, _shop, out Vector3 spot) || !SetDestination(spot))
                {
                    return Progress.Running;
                }

                _place = place;
                Refill();
            }

            Progress walk = Walk();
            if (walk == Progress.Failed)
            {
                _place = -1;
            }

            if (walk != Progress.Done || place > 0) return Progress.Running;

            Face(Till.transform.position);
            Till.Serve(this);
            StopWaiting();
            return Progress.Done;
        }

        public Progress BeginUnload()
        {
            _step.Value = CustomerStep.Unloading;
            _timer = UnloadSeconds;
            return Progress.Running;
        }

        public Progress TickUnload()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return Progress.Running;

            for (int i = 0; i < _goods.Count; i++)
            {
                if (_goods[i].Stage != GoodsStage.Carried) continue;

                SetStage(i, GoodsStage.OnCounter);
                _timer = UnloadSeconds;
                return Progress.Running;
            }

            return Progress.Done;
        }

        public Progress BeginScanning()
        {
            _step.Value = CustomerStep.Scanning;
            Wait(config.TillPatience);
            return Progress.Running;
        }

        public Progress TickScanning()
        {
            for (int i = 0; i < _goods.Count; i++)
            {
                if (_goods[i].Stage == GoodsStage.Bagged) continue;

                return _waited < _limit ? Progress.Running : RunOutOfPatience();
            }

            return Progress.Done;
        }

        public Progress BeginPay()
        {
            _paid = false;
            _cash.Value = ShoppingRules.Tender(Total, config.ExactCashChance, _random);
            _step.Value = CustomerStep.Paying;
            Wait(config.TillPatience);
            return Progress.Running;
        }

        public Progress TickPay()
        {
            if (_paid)
            {
                StopWaiting();
                LeaveQueue();
                return Progress.Done;
            }

            return _waited < _limit ? Progress.Running : RunOutOfPatience();
        }

        /// Leaves without buying: out of the queue, and everything unpaid back where it can go.
        public Progress GiveUp()
        {
            StopWaiting();
            DropPendingWants();
            _cash.Value = 0;
            LeaveQueue();
            for (int i = 0; i < _goods.Count; i++)
            {
                Goods goods = _goods[i];
                if (goods.IsFish)
                {
                    ShopWares.Return(goods.Fish.ToCatch(fishing));
                }
                else
                {
                    ShopWares.Return(goods.Item, products);
                }
            }

            _goods.Clear();
            return Progress.Done;
        }

        public Progress BeginLeave()
        {
            RateVisit();
            _step.Value = CustomerStep.Leaving;
            if (SetDestination(_spawner.RandomPoint())) return Progress.Running;

            _gone = true;
            return Progress.Done;
        }

        public Progress TickLeave()
        {
            if (Walk() == Progress.Running) return Progress.Running;

            _gone = true;
            return Progress.Done;
        }

        private Progress RunOutOfPatience()
        {
            _lostPatience = true;
            _remark.Value = Remark.WaitedTooLong;
            return Progress.Failed;
        }

        private bool AnyPending()
        {
            for (int i = 0; i < _wants.Count; i++)
            {
                if (_wants[i].State == WantState.Pending) return true;
            }

            return false;
        }

        // Once, and not at all if it never got in, or closing time is why it is going.
        private void RateVisit()
        {
            if (_rated || !_cameIn || _shutOut || _reputation == null) return;

            _rated = true;
            int got = 0;
            for (int i = 0; i < _wants.Count; i++)
            {
                if (_wants[i].State == WantState.Got)
                {
                    got++;
                }
            }

            _reputation.Record(ReputationRules.Rate(_reputation.Config, _paid, got, _wants.Count, _lostPatience,
                _shortChanged));
        }

        private List<Want> OthersWants()
        {
            _claimed.Clear();
            foreach (Customer other in FindObjectsByType<Customer>())
            {
                for (int i = 0; other != this && other.IsSpawned && i < other.WantCount; i++)
                {
                    _claimed.Add(other.GetWant(i));
                }
            }

            return _claimed;
        }

        // Done shopping, so what it had not got to is free for others.
        private void DropPendingWants()
        {
            _current.Value = -1;
            for (int i = 0; i < _wants.Count; i++)
            {
                Want want = _wants[i];
                if (want.State != WantState.Pending) continue;

                want.State = WantState.GivenUp;
                _wants[i] = want;
            }
        }

        private bool RefusesPrice(ISellable item)
        {
            // A shop people like, and like the look of, can ask more before they balk.
            float accepted = _reputation != null ? _reputation.Prices : 1f;
            float chance = ShoppingRules.BuyChance(_prices.Get(item), Mathf.RoundToInt(item.DefaultPrice * accepted),
                config.RefusalPriceFactor);
            if (_random.NextDouble() < chance) return false;

            _remark.Value = Remark.TooPricey;
            return true;
        }

        private bool TryFindWare(Want want, out Transform ware, out Vector3 approach)
        {
            if (want.IsFish)
            {
                FishSO species = fishing.Fish[want.Item];
                foreach (FishTank tank in FindObjectsByType<FishTank>())
                {
                    for (int i = 0; tank.IsSpawned && tank.Tank.ForSale && i < tank.Contents.Count; i++)
                    {
                        if (tank.Contents[i].Species != species) continue;
                        if (!ShopWares.TryFindApproach(tank.transform, _shop, agent, _path, out approach)) break;

                        ware = tank.transform;
                        return true;
                    }
                }
            }
            else
            {
                foreach (ProductShelf shelf in FindObjectsByType<ProductShelf>())
                {
                    for (int spot = 0; shelf.IsSpawned && spot < shelf.SpotCount; spot++)
                    {
                        SpotStock stock = shelf.GetStock(spot);
                        if (stock.IsEmpty || stock.Product != want.Item) continue;
                        if (!ShopWares.TryFindApproach(shelf.transform, _shop, agent, _path, out approach)) break;

                        ware = shelf.transform;
                        return true;
                    }
                }
            }

            ware = null;
            approach = default;
            return false;
        }

        private void LeaveQueue()
        {
            if (Till != null)
            {
                Till.Leave(this);
            }
        }

        private bool CanReach(Vector3 point)
        {
            return agent.isOnNavMesh && agent.CalculatePath(point, _path)
                && _path.status == NavMeshPathStatus.PathComplete;
        }

        private bool SetDestination(Vector3 wanted)
        {
            _stuckTime = 0f;
            if (!agent.isOnNavMesh) return false;
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, agent.areaMask)) return false;
            if (!agent.CalculatePath(hit.position, _path) || _path.status != NavMeshPathStatus.PathComplete) return false;

            return agent.SetPath(_path);
        }

        private Progress Walk()
        {
            if (agent.pathPending) return Progress.Running;

            if (agent.remainingDistance <= agent.stoppingDistance + ArrivalMargin)
            {
                agent.ResetPath();
                return Progress.Done;
            }

            _stuckTime = agent.velocity.sqrMagnitude < StuckSpeed * StuckSpeed ? _stuckTime + Time.deltaTime : 0f;
            if (_stuckTime < StuckSeconds) return Progress.Running;

            agent.ResetPath();
            return Progress.Failed;
        }

        private void Face(Vector3 point)
        {
            Vector3 towards = point - transform.position;
            towards.y = 0f;
            if (towards.sqrMagnitude > 0f)
            {
                transform.rotation = Quaternion.LookRotation(towards);
            }
        }

        private void Wait(float seconds)
        {
            _limit = _grumbling.Value ? seconds * _dirt.Config.DirtyPatience : seconds;
            Refill();
        }

        private void Refill()
        {
            _waited = 0f;
            _patience.Value = 1f;
        }

        private void StopWaiting()
        {
            _limit = 0f;
            _waited = 0f;
        }

        private void Resolve(WantState state)
        {
            Want want = _wants[_current.Value];
            want.State = state;
            _wants[_current.Value] = want;
        }

        private void SetStage(int index, GoodsStage stage)
        {
            Goods goods = _goods[index];
            goods.Stage = stage;
            _goods[index] = goods;
        }

        private void OnListChanged(SyncListOperation operation)
        {
            // Complete marks the end of a batch of edits, so listeners never see a half-rebuilt list.
            if (operation == SyncListOperation.Complete)
            {
                Notify();
            }
        }

        private void Notify()
        {
            _prompt = null;
            Changed?.Invoke();
        }
    }
}
