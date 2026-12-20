using System;
using CatQuarium.Environment.World;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// Rules of one angler's fishing, independent of input and scene objects.
    public class FishingSession
    {
        private const float StaminaFloorMargin = 0.001f;
        private const float DragLimitMargin = 0.01f;

        private readonly FishingSO _config;
        private readonly Func<float> _random;

        private WaterType _water;
        internal HotspotHit Hit { get; private set; }
        private FishSO _fish;
        private float _timer;
        private float _fightTime;

        public event Action<FishingState> StateChanged;
        public event Action<bool> PullChanged;
        public event Action<FishCatch> Caught;
        public event Action<LossReason> Lost;

        /// <param name="config">Tuning and fish list.</param>
        /// <param name="random">Source of values from 0 to 1.</param>
        public FishingSession(FishingSO config, Func<float> random)
        {
            _config = config;
            _random = random;
        }

        public FishingState State { get; private set; }
        public float CastCharge { get; private set; }
        public float Tension { get; private set; }

        /// Metres from the player to the bobber.
        public float Distance { get; private set; }

        /// How far the bobber was when the fish was hooked.
        public float StartDistance { get; private set; }

        /// How close the fish is to being landed, from 0 (it got away) to 1 (the bobber is at the player).
        public float Progress => Mathf.Clamp01(1f - (Distance - _config.CatchDistance)
                                                   / (StartDistance + _config.DragLimit - _config.CatchDistance));
        public bool IsFishPulling { get; private set; }

        /// Direction the fish pulls, in radians: 0 is right and a quarter turn is up.
        public float PullAngle { get; private set; }

        /// The fish's remaining fight, from 1 down to 0.
        public float Stamina { get; private set; }

        /// A tired fish stops pulling and can be reeled in fast.
        public bool IsTired { get; private set; }

        /// The rarest kind of fish the rod can take.
        public FishRarity BestRarity { get; set; }
        /// The rod upgrade level, which limits some fish.
        public int RodLevel { get; set; }

        /// Shortens the wait for a bite and speeds up reeling.
        public float RodSpeed { get; set; } = 1f;

        /// Starts building cast power. Only valid when idle.
        public void BeginCharge()
        {
            if (State != FishingState.Idle) return;

            CastCharge = 0f;
            SetState(FishingState.Charging);
        }

        /// Ends charging and returns the launch speed of the bobber.
        public float ReleaseCast()
        {
            if (State != FishingState.Charging) return 0f;

            SetState(FishingState.Casting);
            return Mathf.Lerp(_config.MinCastSpeed, _config.MaxCastSpeed, CastCharge);
        }

        /// <summary>
        /// Reports that the bobber landed in water. A cast that lands too close to the player fails.
        /// </summary>
        /// <param name="water">The water it landed in.</param>
        /// <param name="distance">Metres from the player to the bobber.</param>
        /// <param name="hit">Bonuses earned where the bobber touched down, retained until the catch.</param>
        public void Land(WaterType water, float distance, HotspotHit hit = HotspotHit.None)
        {
            if (State != FishingState.Casting) return;

            if (distance < _config.MinCastDistance)
            {
                Fail(LossReason.TooClose);
                return;
            }

            _water = water;
            Hit = hit;
            Distance = distance;
            _timer = BiteWait();
            SetState(FishingState.Waiting);
        }

        /// <summary>
        /// Strikes: hooks a biting fish, or reels in an untouched line.
        /// </summary>
        /// <param name="distance">Metres from the player to the bobber now.</param>
        public void Hook(float distance)
        {
            if (State == FishingState.Waiting)
            {
                Cancel();
            }
            else if (State == FishingState.Bite)
            {
                Tension = _config.StartTension;
                Distance = distance;
                StartDistance = distance;
                Stamina = 1f;
                IsTired = false;
                _fightTime = 0f;
                IsFishPulling = false;
                BeginPull();
                SetState(FishingState.Reeling);
                PullChanged?.Invoke(true);
            }
        }

        /// Returns to idle without reporting a loss.
        public void Cancel()
        {
            if (State == FishingState.Idle) return;

            IsFishPulling = false;
            Hit = HotspotHit.None;
            SetState(FishingState.Idle);
        }

        /// Ends the attempt as a loss.
        public void Fail(LossReason reason)
        {
            if (State == FishingState.Idle) return;

            Cancel();
            Lost?.Invoke(reason);
        }

        /// <summary>
        /// Advances time.
        /// </summary>
        /// <param name="deltaTime">Seconds since the last call.</param>
        /// <param name="fight">Which way the player leans the rod, up to length one.</param>
        /// <param name="reeling">Whether the reel is being wound.</param>
        public void Tick(float deltaTime, Vector2 fight, bool reeling)
        {
            switch (State)
            {
                case FishingState.Charging:
                    CastCharge = Mathf.Clamp01(CastCharge + deltaTime / _config.ChargeTime);
                    break;
                case FishingState.Waiting:
                    TickWaiting(deltaTime);
                    break;
                case FishingState.Bite:
                    _timer -= deltaTime;
                    if (_timer <= 0f)
                    {
                        Fail(LossReason.MissedBite);
                    }

                    break;
                case FishingState.Reeling:
                    TickReeling(deltaTime, fight, reeling);
                    break;
            }
        }

        private float BiteWait()
        {
            float wait = Roll(_config.BiteDelay) / RodSpeed;
            return Hit == HotspotHit.None ? wait : wait * _config.HotspotWait;
        }

        private void TickWaiting(float deltaTime)
        {
            _timer -= deltaTime;
            if (_timer > 0f) return;

            _fish = _config.PickFish(_water, _random(), BestRarity, RodLevel);
            if (_fish == null)
            {
                _timer = BiteWait();
                return;
            }

            _timer = _config.HookWindow;
            SetState(FishingState.Bite);
        }

        private void TickReeling(float deltaTime, Vector2 fight, bool reeling)
        {
            TickPull(deltaTime);

            // Leaning directly away from the pull scores 1, directly into it -1.
            float counter = 0f;
            if (IsFishPulling)
            {
                Vector2 pull = new Vector2(Mathf.Cos(PullAngle), Mathf.Sin(PullAngle));
                counter = Mathf.Clamp(-Vector2.Dot(fight, pull), -1f, 1f);
                float held = Mathf.Max(counter, 0f);
                float strain = _config.TensionRise * _config.PullTensionMultiplier * _fish.Strength;
                Tension += strain * (1f - counter) * deltaTime - _config.TensionFall * held * deltaTime;
                Distance += _config.DragSpeed * _fish.Strength * (1f - held) * deltaTime;
                LimitDrag(held, deltaTime);
                Stamina -= _config.StaminaDrain * held / _fish.Strength * deltaTime;
            }
            else
            {
                Tension -= _config.TensionFall * deltaTime;
            }

            if (reeling)
            {
                if (IsTired)
                {
                    Distance -= _config.ReelSpeed * RodSpeed * deltaTime;
                }
                else
                {
                    // Winding in against a fish that still has fight in it strains the line, most when it pulls.
                    float strain = _config.ReelStrain * (IsFishPulling ? _config.PullTensionMultiplier : 1f);
                    Distance -= _config.ActiveReelSpeed * RodSpeed / _fish.Strength * deltaTime;
                    Tension += strain * deltaTime;
                }
            }

            UpdateTired(deltaTime, reeling);
            Tension = Mathf.Clamp01(Tension);
            Stamina = Mathf.Clamp01(Stamina);

            if (Tension >= 1f)
            {
                Fail(LossReason.LineSnapped);
            }
            else if (Progress >= 1f)
            {
                CatchFish();
            }
        }

        // A fish can drag the bobber only so far, so it never gets away before it tires. Held at the limit the line
        // goes taut, but only once the minimum fight time has passed, so pulling alone cannot end a short fight.
        private void LimitDrag(float held, float deltaTime)
        {
            float limit = StartDistance + _config.DragLimit - DragLimitMargin;
            if (Distance < limit) return;

            Distance = limit;
            if (_fightTime >= _config.MinFightTime)
            {
                Tension += _config.TautStrain * (1f - held) * deltaTime;
            }
        }

        // A fish always wears down, and never sooner than the minimum fight time. Once tired it only recovers while
        // the reel is idle, so winding it in cannot be undone by it getting its breath back.
        private void UpdateTired(float deltaTime, bool reeling)
        {
            if (!IsTired)
            {
                _fightTime += deltaTime;
                Stamina -= _config.BaseStaminaDrain * deltaTime;
                if (_fightTime < _config.MinFightTime)
                {
                    Stamina = Mathf.Max(Stamina, _config.TiredThreshold + StaminaFloorMargin);
                }

                if (Stamina > _config.TiredThreshold) return;

                IsTired = true;
                StopPulling();
                return;
            }

            // The fish gets its breath back whether or not it is being reeled in, so the player has a limited window.
            Stamina += _config.StaminaRecover * deltaTime;
            if (Stamina >= _config.RecoveredThreshold)
            {
                IsTired = false;
                BeginPull();
                PullChanged?.Invoke(true);
            }
        }

        /// The fish has hit the edge of where it can swim, so it pulls the other way.
        public void TurnAround()
        {
            if (State != FishingState.Reeling || !IsFishPulling) return;

            PullAngle = Mathf.Approximately(PullAngle, 0f) ? Mathf.PI : 0f;
            _timer = Roll(_config.PullChangeInterval);
        }

        private void TickPull(float deltaTime)
        {
            if (IsTired) return;

            _timer -= deltaTime;
            if (_timer > 0f) return;

            // The fish never rests: it just picks a new side, at random, over and over.
            BeginPull();
        }

        private void BeginPull()
        {
            IsFishPulling = true;
            _timer = Roll(_config.PullChangeInterval);
            PullAngle = _random() < 0.5f ? 0f : Mathf.PI;
        }

        private void StopPulling()
        {
            if (!IsFishPulling) return;

            IsFishPulling = false;
            PullChanged?.Invoke(false);
        }

        private void CatchFish()
        {
            float quality = _random();
            float mutation = _config.MutationChance;
            if ((Hit & HotspotHit.Centre) != 0)
            {
                quality = Mathf.Lerp(_config.CentreQuality, 1f, quality);
            }

            if ((Hit & HotspotHit.Golden) != 0)
            {
                mutation += _config.GoldenMutationBonus;
            }

            FishCatch fishCatch = new FishCatch(_fish, quality, _random() < mutation);
            Cancel();
            Caught?.Invoke(fishCatch);
        }

        private float Roll(Vector2 range)
        {
            return Mathf.Lerp(range.x, range.y, _random());
        }

        private void SetState(FishingState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
