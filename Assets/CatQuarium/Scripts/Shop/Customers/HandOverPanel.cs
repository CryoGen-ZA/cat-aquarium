using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Aquatics.Tanks;
using CatQuarium.Core.UI;
using CatQuarium.Player;
using CatQuarium.Player.Interaction;
using CatQuarium.Shop.Economy;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Customers
{
    /// Serves a waiting customer at the glass. Keeps the fish in stock until the bag is sealed.
    public class HandOverPanel : InteractionPanel
    {
        private const float GlideSeconds = 0.35f;
        private const float ViewFill = 0.72f;
        private const float StickSpeed = 0.65f;

        [SerializeField] private PlayerFishBucket bucket;
        [SerializeField] private Camera view;

        private readonly List<int> _indices = new List<int>();
        private RowList _list;
        private Label _title;
        private Label _request;
        private Label _hint;
        private VisualElement _sources;
        private VisualElement _service;
        private VisualElement _net;
        private VisualElement _bag;
        private VisualElement _water;
        private VisualElement _band;
        private VisualElement _model;
        private FishPreview _preview;
        private ViewGlide _glide;
        private Pose? _pose;
        private Customer _customer;
        private CustomerDisplay _display;
        private bool _sent;
        private FishTank _tank;
        private TankFishView _fish;
        private FishSO _reserved;
        private Want _want;
        private int _order;
        private int _index;
        private FishRecord _record;
        private Vector2 _pointer;
        private bool _stick;
        private bool _waitForRelease;
        private bool _fromTank;
        private bool _first;
        private int _hover;
        private float _fill;
        private float _finished;
        private string _goal;

        protected override string PanelName => "handOverPanel";

        private void OnValidate()
        {
            if (view == null || bucket == null)
            {
                Debug.LogError($"{name}: serving fish needs the player camera and bucket.", this);
            }
        }

        private void OnEnable()
        {
            VisualElement root = Panel;
            VisualElement host = root.Q("handOverList");
            host.Clear();
            _title = root.Q<Label>("handOverTitle");
            _list = new RowList(host, "Choose", "Restock this tank or bring a matching fish in your bucket.");
            _list.Clicked += SelectSource;
            _sources = root.Q("fishSources");
            _service = root.Q("fishService");
            _request = root.Q<Label>("serviceRequest");
            _hint = root.Q<Label>("serviceHint");
            _net = root.Q("scoop");
            _net.generateVisualContent += DrawMesh;
            _bag = root.Q("bagStage");
            _water = root.Q("bagWater");
            _band = root.Q("bagBand");
            _model = root.Q("bagFish");
            _glide ??= new ViewGlide(view);
            Hide();
        }

        private void LateUpdate()
        {
            _glide.Update(_pose, GlideSeconds);
            if (ReferenceEquals(_customer, null)) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            if (_finished > 0f)
            {
                _finished -= Time.deltaTime;
                if (_finished <= 0f)
                {
                    Close();
                }

                return;
            }

            if (_customer == null || !_customer.IsSpawned || _customer.CurrentWant != _order
                || !_customer.TryGetFishWanted(out _) || (_fromTank && _tank == null))
            {
                Close();
                return;
            }

            if (_waitForRelease)
            {
                _waitForRelease = TankPointer.Held;
                return;
            }

            if (_index >= 0)
            {
                FillBag();
            }
            else if (_fromTank)
            {
                Aim();
            }
        }

        private void OnDisable()
        {
            Close();
            _list.Clicked -= SelectSource;
            _net.generateVisualContent -= DrawMesh;
            _preview?.Dispose();
            _preview = null;
        }

        /// Goes straight to the net unless there is also a choice of fish in the bucket.
        public void Open(Customer customer)
        {
            if (!customer.TryGetFishWanted(out FishSO reserved) || !TryOpenPanel()) return;

            _customer = customer;
            _customer.BagAccepted += OnAccepted;
            _sent = false;
            _order = customer.CurrentWant;
            _reserved = reserved;
            _want = customer.GetWant(_order);
            _goal = ShoppingRules.Request(_want.Preference, reserved);
            _title.text = _goal;
            _tank = customer.ServingTank;
            _fish = _tank != null ? _tank.GetComponentInChildren<TankFishView>() : null;
            _index = -1;
            _finished = 0f;
            _first = true;
            _fromTank = false;
            _service.AddToClassList("hidden");
            _sources.RemoveFromClassList("hidden");
            bucket.Changed += Refresh;
            Refresh();
            if (_indices.Count == 1 && _indices[0] == -1)
            {
                SelectSource(0);
            }
            else
            {
                _list.Select(0);
            }
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            bucket.Changed -= Refresh;
            if (!ReferenceEquals(_customer, null))
            {
                _customer.BagAccepted -= OnAccepted;
            }

            if (_display != null)
            {
                _display.MakeRoom(false);
                _display = null;
            }

            if (_fish != null)
            {
                _fish.LiftNet();
            }

            if (_preview != null)
            {
                _preview.Active = false;
            }

            if (_pose.HasValue)
            {
                _pose = null;
                _glide.Begin();
            }

            CoverHud(false);
            _customer = null;
            _tank = null;
            _fish = null;
        }

        private bool Matches(FishSO species)
        {
            return ShoppingRules.Accepts(_want.Preference, _reserved, species);
        }

        private void Refresh()
        {
            _indices.Clear();
            _list.Begin();
            if (_fish != null && _tank.FishCount > 0)
            {
                _indices.Add(-1);
                _list.Add("Use the net at this tank");
            }

            for (int i = 0; i < bucket.Count; i++)
            {
                FishCatch fish = bucket.Get(i);
                if (!Matches(fish.Species)) continue;

                _indices.Add(i);
                _list.Add($"Bucket    {fish.Describe()}");
            }

            _list.End();
        }

        private void SelectSource(int row)
        {
            if (_customer == null || row >= _indices.Count) return;

            bucket.Changed -= Refresh;
            int index = _indices[row];
            _fromTank = index < 0;
            _sources.AddToClassList("hidden");
            _service.RemoveFromClassList("hidden");
            _bag.AddToClassList("hidden");
            _net.RemoveFromClassList("hidden");
            CoverHud(true);
            UnityEngine.Cursor.visible = false;
            if (!_fromTank)
            {
                StartBag(index, bucket.GetRecord(index));
                return;
            }

            TankAlgaeView glass = _tank != null ? _tank.GetComponentInChildren<TankAlgaeView>() : null;
            if (glass == null || _fish == null)
            {
                Close();
                return;
            }

            _display = _customer.GetComponent<CustomerDisplay>();
            _display.MakeRoom(true);
            _pose = glass.Facing(Player.transform.position).ViewFrom(view, ViewFill);
            _glide.Begin();
            _request.text = _want.Preference == FishPreference.None ? $"Net a {_goal}" : _goal;
            _pointer = new Vector2(Screen.width, Screen.height) * 0.5f;
            _stick = false;
            _waitForRelease = true;
            _hover = -2;
            _hint.text = string.Empty;
        }

        private static void DrawMesh(MeshGenerationContext context)
        {
            Rect bounds = context.visualElement.contentRect;
            float radius = bounds.width * 0.5f;
            Painter2D painter = context.painter2D;
            painter.strokeColor = new Color(0.8f, 0.95f, 1f, 0.4f);
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            for (int i = -4; i <= 4; i++)
            {
                float x = radius * i / 5f;
                float y = Mathf.Sqrt(radius * radius - x * x);
                painter.MoveTo(bounds.center + new Vector2(x, -y));
                painter.LineTo(bounds.center + new Vector2(x, y));
                painter.MoveTo(bounds.center + new Vector2(-y, x));
                painter.LineTo(bounds.center + new Vector2(y, x));
            }

            painter.Stroke();
        }

        private void Aim()
        {
            TankPointer.Move(ref _pointer, ref _stick, StickSpeed);
            float radius = Screen.height * _customer.Config.NetRadius;
            Vector2 point = new Vector2(_pointer.x, Screen.height - _pointer.y);
            Vector2 centre = RuntimePanelUtils.ScreenToPanel(_net.panel, point);
            float size = centre.x - RuntimePanelUtils.ScreenToPanel(_net.panel, point - Vector2.right * radius).x;
            _net.style.left = centre.x - size;
            _net.style.top = centre.y - size;
            _net.style.width = size * 2f;
            _net.style.height = size * 2f;
            int hit = _fish.AimNet(view, _pointer, radius);
            if (_hover != hit)
            {
                _hover = hit;
                _net.EnableInClassList("scoop--ready", hit >= 0);
                _hint.text = hit < 0 ? "Point at a fish    •    Click or A to scoop    •    E to exit"
                    : Describe(_tank.Contents[hit].Species);
            }

            if (!TankPointer.Held) return;

            _waitForRelease = true;
            if (hit < 0 || !Matches(_tank.Contents[hit].Species))
            {
                _first = false;
                _hint.text = hit < 0 ? "Missed! Try again." : "Could you try a different one?";
                return;
            }

            _fish.LiftNet();
            StartBag(hit, _tank.GetRecord(hit));
        }

        private static string Describe(FishSO species)
        {
            string water = species.IsSaltwater ? "Saltwater" : "Freshwater";
            return $"{species.DisplayName}    •    {species.Rarity}    •    {water}    •    Space {species.TankSpace}"
                + "    •    Click or A to scoop";
        }

        private void StartBag(int index, FishRecord record)
        {
            _index = index;
            _record = record;
            _fill = 0f;
            _waitForRelease = true;
            _net.AddToClassList("hidden");
            _bag.RemoveFromClassList("hidden");
            Vector2 band = _customer.Config.PerfectFill;
            _band.style.bottom = Length.Percent(band.x * 100f);
            _band.style.height = Length.Percent((band.y - band.x) * 100f);
            _water.style.height = 0;
            _preview ??= new FishPreview("BagPreview", new Vector3(40f, 10000f, 0f));
            _model.style.backgroundImage = Background.FromRenderTexture(_preview.Texture);
            FishSO species = bucket.Config.Fish[record.Species];
            _preview.Show(species, record.Mutated);
            _request.text = $"Bag the {species.DisplayName}";
            _hint.text = "Hold left click or A to fill    •    Release in the green band    •    E to exit";
        }

        private void FillBag()
        {
            _preview.Tick(Time.deltaTime);
            if (TankPointer.Held)
            {
                _fill = Mathf.Min(1f, _fill + Time.deltaTime / _customer.Config.BagSeconds);
                _water.style.height = Length.Percent(_fill * 100f);
                return;
            }

            if (_fill <= 0f) return;

            bool first = _fromTank && _first;
            _sent = true;
            _finished = 1.5f;
            _hint.text = "Sealing the bag";
            _customer.RequestHandOver(_order, _fromTank, _index, _record, _fill, first);
        }

        private void OnAccepted(int order, int tip)
        {
            if (!_sent || order != _order) return;

            Vector2 band = _customer.Config.PerfectFill;
            _request.text = _customer.Config.IsPerfect(_fill) ? "Perfect fill!" :
                _fill > band.y ? "Splash! Draining the extra water" : "Topping up the bag";
            _water.style.height = Length.Percent((band.x + band.y) * 50f);
            _hint.text = tip > 0 ? $"{Money.Format(tip)} tip at checkout" : "Sealing the bag";
            _finished = 0.8f;
        }
    }
}
