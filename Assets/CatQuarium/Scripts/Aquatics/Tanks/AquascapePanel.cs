using System.Collections.Generic;
using CatQuarium.Player.Interaction;
using CatQuarium.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// The local player decorating a display tank: the camera moves up to the glass, a panel at the side offers things
    /// to put in, and the cursor sculpts and paints the ground, places pieces, drags them about and turns hardscape by
    /// its gimbal. A gamepad moves the cursor with the left stick. E or Escape leaves.
    /// </summary>
    public class AquascapePanel : InteractionPanel
    {
        private const int GroundTab = 0;
        private const int HardscapeTab = 1;
        private const int PlantTab = 2;
        private const int LightTab = 3;
        private static readonly string[] TabNames = { "Substrate", "Hardscape", "Plants", "Light" };

        // Screen heights a second.
        private const float StickSpeed = 0.6f;
        private const float Turn = 15f;
        private const float SizeStep = 0.1f;
        private const float BrushStep = 0.02f;
        // How the camera frames the tank: its tilt, the height it looks at and the share of the free width it fills.
        private const float ViewPitch = 18f;
        private const float ViewHeight = 0.22f;
        private const float ViewFill = 0.88f;
        private const int RingPoints = 48;
        private const float RingWidth = 0.005f;
        private const float RingLift = 0.006f;
        private const string ChosenClass = "button--chosen";
        // For the gimbal: how near a ring the pointer must be and how fast dragging turns, both in panel units.
        private const float RingReach = 10f;
        private const float DegreesPerUnit = 0.9f;
        private const float SnapAngle = 15f;
        private const float SendSeconds = 0.1f;
        // How long a finished turn is still shown from here, while the host's answer is on its way.
        private const float SettleSeconds = 0.5f;
        private const float MinRingRadius = 0.07f;
        private const float MaxRingRadius = 0.22f;
        // How far the pointer must travel, in panel units, before a press on a piece moves it.
        private const float DragThreshold = 8f;

        [SerializeField] private Camera view;
        [SerializeField] private float glideSeconds = 0.35f;
        [Tooltip("For the ring that shows where the brush will act.")]
        [SerializeField] private Material brushMaterial;

        private Aquascape _aquascape;
        private AquascapeView _shown;
        private FishTank _tank;
        private ViewGlide _glide;
        private VisualElement _side;
        private VisualElement _content;
        private VisualElement _tabs;
        private VisualElement _reticle;
        private Label _status;
        private Label _hint;
        private Button _clear;
        private LineRenderer _brushRing;
        private GameObject _preview;
        private Vector2 _pointer;
        private bool _stick;
        private int _openedFrame;
        private int _tab;
        // The piece being placed, -1 for none.
        private int _piece = -1;
        private SubstrateTool _tool = SubstrateTool.Raise;
        private float _brushRadius = 0.12f;
        private float _yaw;
        private float _size = 1f;
        private bool _sculpting;
        private float _levelTarget;
        private float _nextStroke;
        private bool _confirmingClear;
        private Gimbal _gimbal;
        // The placed piece the gimbal is on, 0 for none.
        private int _selected;
        // The ring being dragged, -1 for none.
        private int _ring = -1;
        private Vector2 _grabbedAt;
        private Vector2 _along;
        private Quaternion _before;
        // The selected piece as this player has it while moving or turning it.
        private AquaPiece _handled;
        // A press on a piece that may become a drag.
        private bool _moving;
        private bool _dragged;
        private Vector2 _pressedAt;
        // From the pointer to the foot of the piece on screen, so that taking hold of one does not make it jump.
        private Vector2 _grabOffset;
        private float _nextSend;
        private float _settledAt;
        // A piece asked for and not yet seen, to be selected when it arrives.
        private int _awaitedItem = -1;
        private int _awaitedAfter;
        // The look last chosen for each plant.
        private readonly Dictionary<int, int> _variants = new Dictionary<int, int>();

        protected override string PanelName => "aquascapePanel";

        private void OnEnable()
        {
            _glide ??= new ViewGlide(view);
            _side = Panel.Q("aquaSide");
            _tabs = Panel.Q("aquaTabs");
            _content = Panel.Q("aquaContent");
            _status = Panel.Q<Label>("aquaStatus");
            _hint = Panel.Q<Label>("aquaHint");
            _reticle = Panel.Q("aquaPointer");
            _gimbal?.RemoveFromHierarchy();
            _gimbal = new Gimbal();
            // Behind the side panel and the pointer.
            Panel.Insert(0, _gimbal);
            Hide();
        }

        private void LateUpdate()
        {
            // Here, after the controller's update, so that the same press does not also free the cursor.
            if (_aquascape != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }

            if (_aquascape == null)
            {
                _glide.Update(null, glideSeconds);
                return;
            }

            _glide.Update(ViewPose(), glideSeconds);
            Point();
            Act();
        }

        private void OnDisable()
        {
            if (_aquascape != null)
            {
                Close();
            }
        }

        /// Starts decorating a tank, unless another screen is open.
        public bool TryUse(Aquascape aquascape)
        {
            if (!isActiveAndEnabled || !TryOpenPanel()) return false;

            _aquascape = aquascape;
            _shown = aquascape.GetComponent<AquascapeView>();
            _tank = aquascape.GetComponent<FishTank>();
            _tank.Removed += Close;
            aquascape.LooksChanged += ShowContent;
            aquascape.PiecesChanged += OnPiecesChanged;
            _openedFrame = Time.frameCount;
            _pointer = new Vector2(Screen.width * 0.4f, Screen.height * 0.4f);
            _stick = false;
            _sculpting = false;
            _glide.Begin();
            CoverHud(true);
            BuildTabs();
            ShowTab(GroundTab);
            return true;
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            Aquascape aquascape = _aquascape;
            _aquascape = null;
            DropPreview();
            ShowRing(false);
            if (ReferenceEquals(aquascape, null)) return;

            // Not for a tank that is on its way out.
            if (aquascape != null)
            {
                FinishHandling(aquascape);
                _shown.LetGo();
            }

            _selected = 0;
            _ring = -1;
            _moving = false;
            _awaitedItem = -1;
            _gimbal.Hide();

            _tank.Removed -= Close;
            aquascape.LooksChanged -= ShowContent;
            aquascape.PiecesChanged -= OnPiecesChanged;
            _glide.Begin();
            CoverHud(false);
        }

        private Pose ViewPose()
        {
            Transform floor = _aquascape.Floor;
            Vector2 size = _aquascape.FloorSize;
            float halfHeight = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * view.aspect;
            // The side panel covers part of the screen, so the tank is framed in what is left.
            float covered = Mathf.Clamp(_side.resolvedStyle.width / Mathf.Max(1f, Panel.resolvedStyle.width), 0f, 0.5f);
            if (float.IsNaN(covered))
            {
                covered = 0f;
            }

            float distance = size.x * 0.5f / (halfWidth * (1f - covered) * ViewFill);
            Quaternion rotation = floor.rotation * Quaternion.Euler(ViewPitch, 180f, 0f);
            Vector3 focus = floor.TransformPoint(new Vector3(0f, ViewHeight, 0f));
            Vector3 position = focus - rotation * Vector3.forward * (distance + size.y * 0.5f)
                + rotation * Vector3.right * (distance * halfWidth * covered);
            return new Pose(position, rotation);
        }

        private void Point()
        {
            Vector2 move = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;
            if (move != Vector2.zero)
            {
                _stick = true;
                _pointer += move * (StickSpeed * Screen.height * Time.deltaTime);
                _pointer = Vector2.Max(Vector2.zero, Vector2.Min(_pointer, new Vector2(Screen.width, Screen.height)));
            }
            else if (Mouse.current != null && (!_stick || Mouse.current.delta.ReadValue() != Vector2.zero))
            {
                _stick = false;
                _pointer = Mouse.current.position.ReadValue();
            }

            _reticle.EnableInClassList("hidden", !_stick);
            if (_stick && _reticle.panel != null)
            {
                Vector2 spot = PanelPoint();
                _reticle.style.left = spot.x;
                _reticle.style.top = spot.y;
            }
        }

        private Vector2 PanelPoint()
        {
            return RuntimePanelUtils.ScreenToPanel(Panel.panel, new Vector2(_pointer.x, Screen.height - _pointer.y));
        }

        private void Act()
        {
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            bool fresh = Time.frameCount != _openedFrame;
            bool pressed = fresh && (mouse != null && mouse.leftButton.wasPressedThisFrame
                || pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool held = mouse != null && mouse.leftButton.isPressed || pad != null && pad.buttonSouth.isPressed;
            bool remove = fresh && (mouse != null && mouse.rightButton.wasPressedThisFrame
                || pad != null && pad.buttonWest.wasPressedThisFrame);
            bool overSide = _side.worldBound.Contains(PanelPoint());

            // The mouse clicks the panel's buttons by itself; a gamepad's pointer has to be told to.
            if (_stick && overSide && pad != null && pad.buttonSouth.wasPressedThisFrame)
            {
                Submit();
                return;
            }

            Resize(mouse, pad);
            if (!held)
            {
                _sculpting = false;
            }

            Ray ray = view.ScreenPointToRay(_pointer);
            bool onGround = _aquascape.Field.Raycast(OnFloor(ray), out Vector3 hit) && !overSide;
            Vector2 point = new Vector2(hit.x, hit.z);

            if (_tab == GroundTab)
            {
                Sculpt(onGround, point, hit.y, pressed, held);
            }
            else if (_tab == HardscapeTab || _tab == PlantTab)
            {
                CycleVariantOnButton(pad);
                Arrange(onGround, point, pressed && !overSide, held, remove && !overSide, ray);
            }
        }

        private void Resize(Mouse mouse, Gamepad pad)
        {
            float steps = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            int step = steps > 0f ? 1 : steps < 0f ? -1 : 0;
            if (pad != null && pad.dpad.up.wasPressedThisFrame)
            {
                step = 1;
            }
            else if (pad != null && pad.dpad.down.wasPressedThisFrame)
            {
                step = -1;
            }

            AquascapeCatalogSO catalog = _aquascape.Catalog;
            if (step != 0 && _tab == GroundTab)
            {
                _brushRadius = Mathf.Clamp(_brushRadius + step * BrushStep, catalog.MinBrushRadius,
                    catalog.MaxBrushRadius);
                ShowStatus();
            }
            else if (step != 0)
            {
                _size = Mathf.Clamp(_size + step * SizeStep, catalog.MinPieceSize, catalog.MaxPieceSize);
                ShowStatus();
            }

            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame
                || pad != null && pad.rightShoulder.wasPressedThisFrame)
            {
                _yaw = Mathf.Repeat(_yaw + Turn, 360f);
            }
            else if (pad != null && pad.leftShoulder.wasPressedThisFrame)
            {
                _yaw = Mathf.Repeat(_yaw - Turn, 360f);
            }
        }

        private void Sculpt(bool onGround, Vector2 point, float height, bool pressed, bool held)
        {
            ShowRing(onGround);
            if (!onGround) return;

            DrawRing(point, _brushRadius);
            if (pressed)
            {
                _sculpting = true;
                // Levelling keeps to the height the drag started on.
                _levelTarget = height;
                _nextStroke = 0f;
            }

            if (!_sculpting || !held || Time.unscaledTime < _nextStroke) return;

            _nextStroke = Time.unscaledTime + _aquascape.Catalog.StrokeSeconds;
            _aquascape.RequestSculpt(_tool, point, _brushRadius, _levelTarget);
        }

        private void Arrange(bool onGround, Vector2 point, bool pressed, bool held, bool remove, Ray ray)
        {
            if (_ring >= 0)
            {
                Turning(held);
                ShowSelection();
                return;
            }

            if (_moving)
            {
                Moving(held);
                ShowSelection();
                return;
            }

            if (_settledAt > 0f && Time.unscaledTime >= _settledAt)
            {
                _settledAt = 0f;
                _shown.LetGo();
            }

            ShowSelection();
            if (remove)
            {
                if (_shown.TryPick(ray, out int id))
                {
                    if (id == _selected)
                    {
                        Select(0);
                    }

                    _aquascape.RequestRemovePiece(id);
                }
                else
                {
                    Select(0);
                    Choose(-1);
                }
            }

            if (pressed && _selected != 0 && TryGrabRing())
            {
                if (_preview != null)
                {
                    _preview.SetActive(false);
                }

                return;
            }

            if (_preview == null)
            {
                if (pressed)
                {
                    Select(_shown.TryPick(ray, out int id) ? id : 0);
                    StartMove();
                }

                return;
            }

            _preview.SetActive(onGround);
            if (!onGround) return;

            AquascapeView.Stand(_preview.transform, point, _aquascape.Field.HeightAt(point),
                Quaternion.Euler(0f, _yaw, 0f), _size);
            if (pressed && _aquascape.PieceCount < _aquascape.Catalog.MaxPieces)
            {
                Place(point);
            }
        }

        private void Place(Vector2 point)
        {
            int item = _piece;
            if (_aquascape.Catalog.Pieces[item].kind == AquaPieceKind.Hardscape)
            {
                // Put down, so that the gimbal can be used on it straight away.
                _awaitedItem = item;
                _awaitedAfter = 0;
                for (int i = 0; i < _aquascape.PieceCount; i++)
                {
                    _awaitedAfter = Mathf.Max(_awaitedAfter, _aquascape.GetPiece(i).Id);
                }

                Quaternion rotation = Quaternion.Euler(0f, _yaw, 0f);
                Choose(-1);
                _aquascape.RequestAddPiece(item, 0, point, rotation, _size);
                return;
            }

            _aquascape.RequestAddPiece(item, VariantOf(item), point, Quaternion.Euler(0f, _yaw, 0f), _size);
        }

        private void OnPiecesChanged()
        {
            ShowStatus();
            if (_awaitedItem < 0) return;

            for (int i = 0; i < _aquascape.PieceCount; i++)
            {
                AquaPiece piece = _aquascape.GetPiece(i);
                if (piece.Id <= _awaitedAfter || piece.Item != _awaitedItem) continue;

                _awaitedItem = -1;
                // Unless the player has moved on to something else meanwhile.
                if (_tab == HardscapeTab && _preview == null)
                {
                    _selected = piece.Id;
                }

                return;
            }
        }

        private void Select(int id)
        {
            if (id == _selected) return;

            FinishHandling(_aquascape);
            _shown.LetGo();
            _settledAt = 0f;
            _selected = id;
            if (id == 0)
            {
                _gimbal.Hide();
                ShowRing(false);
            }
        }

        // The gimbal around selected hardscape, or a ring under a selected plant.
        private void ShowSelection()
        {
            ShowRing(false);
            if (_selected == 0 || !_shown.TryGet(_selected, out AquaPiece piece, out Vector3 centre, out float radius))
            {
                _gimbal.Hide();
                return;
            }

            if (_shown.TryGetShape(_selected, out Transform shape))
            {
                SelectionOutline.Draw(shape, _aquascape.Catalog, view);
            }

            bool isPlant = _aquascape.Catalog.Pieces[piece.Item].kind == AquaPieceKind.Plant;
            _gimbal.Show(view, centre, Mathf.Clamp(radius, MinRingRadius, MaxRingRadius), _aquascape.Floor.rotation,
                _ring, isPlant);
        }

        private bool TryGrabRing()
        {
            int ring = _gimbal.Find(PanelPoint(), RingReach, out Vector2 along);
            if (ring < 0 || !_shown.TryGet(_selected, out AquaPiece piece, out _, out _)) return false;

            _ring = ring;
            _along = along;
            _grabbedAt = PanelPoint();
            _handled = piece;
            _before = piece.Rotation;
            _settledAt = 0f;
            _nextSend = 0f;
            return true;
        }

        private void Turning(bool held)
        {
            // Someone else may take the piece out while it is being turned.
            if (!_shown.TryGet(_selected, out _, out _, out _))
            {
                Abandon();
                return;
            }

            if (!held)
            {
                FinishHandling(_aquascape);
                return;
            }

            float angle = Gimbal.Angle(PanelPoint() - _grabbedAt, _along, DegreesPerUnit);
            if (Keyboard.current != null && Keyboard.current.shiftKey.isPressed)
            {
                angle = Mathf.Round(angle / SnapAngle) * SnapAngle;
            }

            // Around the tank's axes, not the piece's own, so that each ring always does the same thing.
            _handled.Rotation = Quaternion.AngleAxis(angle, Gimbal.Axis(_ring)) * _before;
            _shown.Hold(_handled);
            if (Time.unscaledTime < _nextSend) return;

            _nextSend = Time.unscaledTime + SendSeconds;
            _aquascape.RequestRotatePiece(_selected, _handled.Rotation);
        }

        private void StartMove()
        {
            if (_selected == 0 || !_shown.TryGet(_selected, out AquaPiece piece, out _, out _)) return;

            Vector2 at = new Vector2(piece.X, piece.Z);
            Vector3 foot = new Vector3(at.x, _aquascape.Field.HeightAt(at), at.y);
            _grabOffset = (Vector2)view.WorldToScreenPoint(_aquascape.Floor.TransformPoint(foot)) - _pointer;
            _handled = piece;
            _moving = true;
            _dragged = false;
            _pressedAt = PanelPoint();
            _settledAt = 0f;
            _nextSend = 0f;
        }

        private void Moving(bool held)
        {
            if (!_shown.TryGet(_selected, out _, out _, out _))
            {
                Abandon();
                return;
            }

            if (!held)
            {
                FinishHandling(_aquascape);
                return;
            }

            // So that a click which only selects does not nudge.
            _dragged |= Vector2.Distance(PanelPoint(), _pressedAt) > DragThreshold;
            if (!_dragged || !TryFindFloor(view.ScreenPointToRay(_pointer + _grabOffset), out Vector2 to)) return;

            to = AquaPiece.Inside(to, _aquascape.FloorSize);
            _handled.X = to.x;
            _handled.Z = to.y;
            _shown.Hold(_handled);
            if (Time.unscaledTime < _nextSend) return;

            _nextSend = Time.unscaledTime + SendSeconds;
            _aquascape.RequestMovePiece(_selected, to);
        }

        // The ground a ray points at, or beyond its edges the level of the floor, so a drag can run into the glass.
        private bool TryFindFloor(Ray ray, out Vector2 point)
        {
            Ray local = OnFloor(ray);
            if (_aquascape.Field.Raycast(local, out Vector3 hit))
            {
                point = new Vector2(hit.x, hit.z);
                return true;
            }

            bool met = new Plane(Vector3.up, Vector3.zero).Raycast(local, out float distance);
            hit = local.GetPoint(distance);
            point = new Vector2(hit.x, hit.z);
            return met;
        }

        private Ray OnFloor(Ray ray)
        {
            Transform floor = _aquascape.Floor;
            return new Ray(floor.InverseTransformPoint(ray.origin), floor.InverseTransformDirection(ray.direction));
        }

        // Tells the host where a drag ended up.
        private void FinishHandling(Aquascape aquascape)
        {
            if (_ring >= 0)
            {
                _ring = -1;
                _settledAt = Time.unscaledTime + SettleSeconds;
                aquascape.RequestRotatePiece(_selected, _handled.Rotation);
            }

            if (!_moving) return;

            _moving = false;
            if (!_dragged) return;

            _settledAt = Time.unscaledTime + SettleSeconds;
            aquascape.RequestMovePiece(_selected, new Vector2(_handled.X, _handled.Z));
        }

        private void Abandon()
        {
            _ring = -1;
            _moving = false;
            _selected = 0;
            _shown.LetGo();
        }

        private int VariantOf(int item)
        {
            return _variants.TryGetValue(item, out int variant) ? variant : 0;
        }

        private void CycleVariantOnButton(Gamepad pad)
        {
            if (_piece >= 0 && (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame
                    || pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                CycleVariant(_piece);
            }
        }

        private void CycleVariant(int item)
        {
            int looks = _aquascape.Catalog.Pieces[item].VariantCount;
            if (looks < 2) return;

            _variants[item] = (VariantOf(item) + 1) % looks;
            Choose(item);
        }

        private void Submit()
        {
            VisualElement element = Panel.panel.Pick(PanelPoint());
            while (element != null && !(element is Button))
            {
                element = element.parent;
            }

            if (element == null) return;

            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = element;
                element.SendEvent(submit);
            }
        }

        private void BuildTabs()
        {
            _tabs.Clear();
            for (int i = 0; i < TabNames.Length; i++)
            {
                int tab = i;
                _tabs.Add(CreateButton(TabNames[i], "aqua__tab", () => ShowTab(tab)));
            }
        }

        private void ShowTab(int tab)
        {
            Select(0);
            _awaitedItem = -1;
            _tab = tab;
            _sculpting = false;
            ShowRing(false);
            Choose(-1);
            for (int i = 0; i < _tabs.childCount; i++)
            {
                _tabs[i].EnableInClassList(ChosenClass, i == tab);
            }
        }

        private void ShowContent()
        {
            if (_aquascape == null) return;

            _content.Clear();
            _clear = null;
            _confirmingClear = false;
            AquascapeCatalogSO catalog = _aquascape.Catalog;
            switch (_tab)
            {
                case GroundTab:
                    for (int i = 0; i < catalog.Substrates.Count; i++)
                    {
                        int substrate = i;
                        AddChoice(catalog.Substrates[i].displayName, i == _aquascape.Substrate,
                            () => _aquascape.RequestSubstrate(substrate));
                    }

                    AddHeader("Brush");
                    VisualElement tools = new VisualElement();
                    tools.AddToClassList("aqua__pairs");
                    _content.Add(tools);
                    foreach (SubstrateTool tool in (SubstrateTool[])System.Enum.GetValues(typeof(SubstrateTool)))
                    {
                        Button choice = AddChoice(NameOf(tool), tool == _tool, () =>
                        {
                            _tool = tool;
                            ShowContent();
                        });
                        tools.Add(choice);
                    }

                    AddHeader(string.Empty);
                    AddChoice("Reset ground", false, () => _aquascape.RequestResetGround());
                    _hint.text = "Hold click: sculpt or paint\nScroll: brush size   E or Esc: done";
                    break;
                case LightTab:
                    for (int i = 0; i < catalog.Lights.Count; i++)
                    {
                        int lamp = i;
                        AddChoice(catalog.Lights[i].displayName, i == _aquascape.Lamp,
                            () => _aquascape.RequestLamp(lamp));
                    }

                    _hint.text = "E or Esc: done";
                    break;
                default:
                    AquaPieceKind kind = _tab == PlantTab ? AquaPieceKind.Plant : AquaPieceKind.Hardscape;
                    AddChoice("Select / move", _piece < 0, () => Choose(-1));
                    AddHeader(string.Empty);
                    for (int i = 0; i < catalog.Pieces.Count; i++)
                    {
                        if (catalog.Pieces[i].kind != kind) continue;

                        int piece = i;
                        int looks = catalog.Pieces[i].VariantCount;
                        string label = i == _piece && looks > 1
                            ? $"{catalog.Pieces[i].displayName}  {VariantOf(i) + 1}/{looks}"
                            : catalog.Pieces[i].displayName;
                        // Pressing the chosen one again moves on to its next look.
                        AddChoice(label, i == _piece, () =>
                        {
                            if (piece == _piece)
                            {
                                CycleVariant(piece);
                                return;
                            }

                            Select(0);
                            Choose(piece);
                        });
                    }

                    AddHeader(string.Empty);
                    _clear = AddChoice("Clear tank", false, Clear);
                    _hint.text = _piece >= 0
                        ? "Click: place   R: turn   Scroll: size\n"
                          + (kind == AquaPieceKind.Plant ? "V: next look   " : string.Empty)
                          + "Right click: remove\nE or Esc: done"
                        : "Drag: move   Click: select\nDrag a ring to rotate (Shift: snap)\n"
                          + "Right click: remove   E or Esc: done";
                    break;
            }

            ShowStatus();
        }

        // Takes two clicks, as there is no undoing it.
        private void Clear()
        {
            if (!_confirmingClear)
            {
                _confirmingClear = true;
                _clear.text = "Click again to clear";
                return;
            }

            _confirmingClear = false;
            _clear.text = "Clear tank";
            _aquascape.RequestClear();
        }

        private static string NameOf(SubstrateTool tool)
        {
            switch (tool)
            {
                case SubstrateTool.PaintMoss: return "Moss";
                case SubstrateTool.PaintGrass: return "Grass";
                case SubstrateTool.ErasePaint: return "Erase";
                default: return tool.ToString();
            }
        }

        private void ShowStatus()
        {
            if (_aquascape == null) return;

            _status.text = _tab == GroundTab
                ? $"Brush {_brushRadius * 100f:0} cm"
                : _tab == LightTab
                    ? string.Empty
                    : $"Pieces {_aquascape.PieceCount}/{_aquascape.Catalog.MaxPieces}   Size {_size * 100f:0}%";
        }

        private void Choose(int piece)
        {
            DropPreview();
            _piece = piece;
            if (piece >= 0)
            {
                GameObject look = _aquascape.Catalog.Pieces[piece].Look(VariantOf(piece));
                _preview = Instantiate(look, _aquascape.Floor);
                _preview.SetActive(false);
            }

            ShowContent();
        }

        private void DropPreview()
        {
            if (_preview != null)
            {
                _preview.SetActive(false);
                Destroy(_preview);
            }

            _preview = null;
            _piece = -1;
        }

        private void AddHeader(string text)
        {
            Label header = new Label(text);
            header.AddToClassList("aqua__header");
            _content.Add(header);
        }

        private Button AddChoice(string text, bool chosen, System.Action clicked)
        {
            Button button = CreateButton(text, "aqua__choice", clicked);
            button.EnableInClassList(ChosenClass, chosen);
            _content.Add(button);
            return button;
        }

        private static Button CreateButton(string text, string style, System.Action clicked)
        {
            // Not focusable: the stick moves the pointer, and must not also walk the focus around.
            Button button = new Button(clicked) { text = text, focusable = false };
            button.AddToClassList("button");
            button.AddToClassList(style);
            return button;
        }

        private void ShowRing(bool show)
        {
            if (_brushRing == null)
            {
                if (!show) return;

                _brushRing = new GameObject("Brush Ring").AddComponent<LineRenderer>();
                _brushRing.sharedMaterial = brushMaterial;
                _brushRing.widthMultiplier = RingWidth;
                _brushRing.loop = true;
                _brushRing.positionCount = RingPoints;
                _brushRing.shadowCastingMode = ShadowCastingMode.Off;
            }

            _brushRing.enabled = show;
        }

        private void DrawRing(Vector2 centre, float radius)
        {
            SubstrateField field = _aquascape.Field;
            Vector2 half = field.Size * 0.5f;
            for (int i = 0; i < RingPoints; i++)
            {
                float angle = i * Mathf.PI * 2f / RingPoints;
                Vector2 point = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                point = Vector2.Max(-half, Vector2.Min(half, point));
                Vector3 local = new Vector3(point.x, field.HeightAt(point) + RingLift, point.y);
                _brushRing.SetPosition(i, _aquascape.Floor.TransformPoint(local));
            }
        }
    }
}
