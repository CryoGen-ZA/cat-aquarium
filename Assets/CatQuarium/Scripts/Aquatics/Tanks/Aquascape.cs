using System;
using System.Collections.Generic;
using CatQuarium.Shop.Building;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// What players have built in a display tank. Shared by all of them; the host makes every change.
    public class Aquascape : NetworkBehaviour
    {
        [SerializeField] private AquascapeCatalogSO catalog;
        [SerializeField] private BuildCatalogSO building;
        [Tooltip("The middle of the tank's floor, facing the front glass.")]
        [SerializeField] private Transform floor;
        [Tooltip("Width and depth of the floor in metres.")]
        [SerializeField] private Vector2 floorSize = new Vector2(1.42f, 0.5f);

        private readonly SyncVar<int> _substrate = new SyncVar<int>();
        private readonly SyncVar<int> _light = new SyncVar<int>();
        private readonly SyncList<byte> _levels = new SyncList<byte>();
        private readonly SyncList<AquaPiece> _pieces = new SyncList<AquaPiece>();
        private readonly SyncList<byte> _paint = new SyncList<byte>();
        private readonly List<int> _changed = new List<int>();

        private SubstrateField _field;
        private SubstrateCover _cover;
        private int _nextId;

        /// Raised after the substrate or lamp is changed.
        public event Action LooksChanged;
        /// Raised after the ground is reshaped.
        public event Action GroundChanged;
        /// Raised after pieces are added, removed, moved or turned.
        public event Action PiecesChanged;
        /// Raised after moss or grass is painted or erased.
        public event Action CoverChanged;

        public AquascapeCatalogSO Catalog => catalog;
        public Transform Floor => floor;
        public Vector2 FloorSize => floorSize;
        public SubstrateField Field => _field ??= catalog.CreateField(floorSize);
        public SubstrateCover Cover => _cover ??= new SubstrateCover(Field);
        public int Substrate => _substrate.Value;
        public int Lamp => _light.Value;
        public int PieceCount => _pieces.Count;
        /// Whether no rock or plant is in it. The shape of the ground does not count.
        public bool IsEmpty => _pieces.Count == 0;

        public AquaPiece GetPiece(int index)
        {
            return _pieces[index];
        }

        private void Awake()
        {
            _substrate.OnChange += (previous, next, asServer) => LooksChanged?.Invoke();
            _light.OnChange += (previous, next, asServer) => LooksChanged?.Invoke();
            _levels.OnChange += OnLevelsChanged;
            _pieces.OnChange += OnPiecesChanged;
            _paint.OnChange += OnPaintChanged;
        }

        public override void OnStartServer()
        {
            _levels.Clear();
            byte[] levels = Field.ToArray();
            for (int i = 0; i < levels.Length; i++)
            {
                _levels.Add(levels[i]);
            }

            _paint.Clear();
            for (int i = 0; i < Cover.Count; i++)
            {
                _paint.Add(Cover[i]);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestSubstrate(int substrate, NetworkConnection sender = null)
        {
            if (!IsInReach(sender) || substrate < 0 || substrate >= catalog.Substrates.Count) return;

            _substrate.Value = substrate;
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestLamp(int lamp, NetworkConnection sender = null)
        {
            if (!IsInReach(sender) || lamp < 0 || lamp >= catalog.Lights.Count) return;

            _light.Value = lamp;
        }

        /// Asks the host for one stroke of a brush.
        [ServerRpc(RequireOwnership = false)]
        public void RequestSculpt(SubstrateTool tool, Vector2 point, float radius, float target,
            NetworkConnection sender = null)
        {
            if (!IsInReach(sender) || float.IsNaN(point.x + point.y + radius + target)) return;

            radius = Mathf.Clamp(radius, catalog.MinBrushRadius, catalog.MaxBrushRadius);
            if (SubstrateCover.IsPaint(tool))
            {
                Cover.Paint(tool, point, radius, catalog.StrokeBlend, _changed);
                foreach (int index in _changed)
                {
                    _paint[index] = Cover[index];
                }

                return;
            }

            Field.Apply(tool, point, radius, catalog.StrokeLift, catalog.StrokeBlend, target, _changed);
            foreach (int index in _changed)
            {
                _levels[index] = Field[index];
            }
        }

        /// Asks the host to flatten the ground again.
        [ServerRpc(RequireOwnership = false)]
        public void RequestResetGround(NetworkConnection sender = null)
        {
            if (!IsInReach(sender)) return;

            Field.Reset();
            MirrorGround();
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestAddPiece(int item, int variant, Vector2 point, Quaternion rotation, float size,
            NetworkConnection sender = null)
        {
            if (IsInReach(sender))
            {
                TryAddPiece(item, variant, point, rotation, size);
            }
        }

        /// Asks the host to slide a piece across the floor. It stays inside the glass.
        [ServerRpc(RequireOwnership = false)]
        public void RequestMovePiece(int id, Vector2 point, NetworkConnection sender = null)
        {
            if (!IsInReach(sender) || float.IsNaN(point.x + point.y)) return;

            for (int i = 0; i < _pieces.Count; i++)
            {
                AquaPiece piece = _pieces[i];
                if (piece.Id != id) continue;

                Vector2 inside = AquaPiece.Inside(point, floorSize);
                piece.X = inside.x;
                piece.Z = inside.y;
                _pieces[i] = piece;
                return;
            }
        }

        /// Asks the host to turn a piece. Plants stay upright whatever is asked.
        [ServerRpc(RequireOwnership = false)]
        public void RequestRotatePiece(int id, Quaternion rotation, NetworkConnection sender = null)
        {
            if (!IsInReach(sender) || !AquaPiece.IsRotation(rotation)) return;

            for (int i = 0; i < _pieces.Count; i++)
            {
                AquaPiece piece = _pieces[i];
                if (piece.Id != id) continue;

                piece.Rotation = AquaPiece.Allowed(catalog.Pieces[piece.Item].kind, rotation);
                _pieces[i] = piece;
                return;
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestRemovePiece(int id, NetworkConnection sender = null)
        {
            if (!IsInReach(sender)) return;

            for (int i = 0; i < _pieces.Count; i++)
            {
                if (_pieces[i].Id != id) continue;

                _pieces.RemoveAt(i);
                return;
            }
        }

        /// Asks the host to take every piece out.
        [ServerRpc(RequireOwnership = false)]
        public void RequestClear(NetworkConnection sender = null)
        {
            if (IsInReach(sender))
            {
                _pieces.Clear();
            }
        }

        /// Puts back a saved substrate, lamp, ground and paint. Host only.
        [Server]
        public void Restore(int substrate, int lamp, IReadOnlyList<byte> levels, IReadOnlyList<byte> paint)
        {
            if (substrate >= 0 && substrate < catalog.Substrates.Count)
            {
                _substrate.Value = substrate;
            }

            if (lamp >= 0 && lamp < catalog.Lights.Count)
            {
                _light.Value = lamp;
            }

            if (Field.TryLoad(levels))
            {
                MirrorGround();
            }

            if (Cover.TryLoad(paint))
            {
                for (int i = 0; i < _paint.Count; i++)
                {
                    if (_paint[i] != Cover[i])
                    {
                        _paint[i] = Cover[i];
                    }
                }
            }
        }

        /// Adds a piece, if it is allowed. Host only.
        [Server]
        public bool TryAddPiece(int item, int variant, Vector2 point, Quaternion rotation, float size)
        {
            if (!AquaPiece.TryMake(catalog, floorSize, _pieces.Count, item, variant, point, rotation, size,
                    out AquaPiece piece))
            {
                return false;
            }

            piece.Id = ++_nextId;
            _pieces.Add(piece);
            return true;
        }

        private void MirrorGround()
        {
            for (int i = 0; i < _levels.Count; i++)
            {
                if (_levels[i] != Field[i])
                {
                    _levels[i] = Field[i];
                }
            }
        }

        private bool IsInReach(NetworkConnection sender)
        {
            NetworkObject player = sender?.FirstObject;
            return player != null && building.IsWithinReach(player.transform.position, transform.position);
        }

        private void OnLevelsChanged(SyncListOperation operation, int index, byte previous, byte next, bool asServer)
        {
            if (operation != SyncListOperation.Complete) return;

            // The host's field is already up to date; a joined player's is brought up to date here.
            if (!IsServerStarted)
            {
                Field.TryLoad(_levels.Collection);
            }

            GroundChanged?.Invoke();
        }

        private void OnPaintChanged(SyncListOperation operation, int index, byte previous, byte next, bool asServer)
        {
            if (operation != SyncListOperation.Complete) return;

            if (!IsServerStarted)
            {
                Cover.TryLoad(_paint.Collection);
            }

            CoverChanged?.Invoke();
        }

        private void OnPiecesChanged(SyncListOperation operation, int index, AquaPiece previous, AquaPiece next,
            bool asServer)
        {
            if (operation == SyncListOperation.Complete)
            {
                PiecesChanged?.Invoke();
            }
        }
    }
}
