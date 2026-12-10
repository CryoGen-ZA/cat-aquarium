using System;
using CatQuarium.Environment.World;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// Rules of one angler's fishing, independent of input and scene objects.
    public class FishingSession
    {
        private readonly FishingSO _config;
        private readonly Func<float> _random;

        private WaterType _water;
        private FishSO _fish;
        private float _timer;
        private float _slackTime;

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
        public float Progress { get; private set; }
        public bool IsFishPulling { get; private set; }

        /// The rarest kind of fish the rod can take.
        public FishRarity BestRarity { get; set; }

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

        /// Reports that the bobber landed in water.
        public void Land(WaterType water)
        {
            if (State != FishingState.Casting) return;

            _water = water;
            _timer = Roll(_config.BiteDelay) / RodSpeed;
            SetState(FishingState.Waiting);
        }

        /// Strikes: hooks a biting fish, or reels in an untouched line.
        public void Hook()
        {
            if (State == FishingState.Waiting)
            {
                Cancel();
            }
            else if (State == FishingState.Bite)
            {
                Tension = _config.StartTension;
                Progress = _config.StartProgress;
                _slackTime = 0f;
                _timer = Roll(_config.RestDuration);
                IsFishPulling = false;
                SetState(FishingState.Reeling);
            }
        }

        /// Returns to idle without reporting a loss.
        public void Cancel()
        {
            if (State == FishingState.Idle) return;

            IsFishPulling = false;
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
        /// <param name="reeling">Whether the reel is being wound.</param>
        public void Tick(float deltaTime, bool reeling)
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
                    TickReeling(deltaTime, reeling);
                    break;
            }
        }

        private void TickWaiting(float deltaTime)
        {
            _timer -= deltaTime;
            if (_timer > 0f) return;

            _fish = _config.PickFish(_water, _random(), BestRarity);
            if (_fish == null)
            {
                _timer = Roll(_config.BiteDelay) / RodSpeed;
                return;
            }

            _timer = _config.HookWindow;
            SetState(FishingState.Bite);
        }

        private void TickReeling(float deltaTime, bool reeling)
        {
            TickPull(deltaTime);

            if (reeling)
            {
                float strain = IsFishPulling ? _config.PullTensionMultiplier * _fish.Strength : 1f;
                float gain = IsFishPulling ? _config.PullingReelFactor : 1f;
                Tension += _config.TensionRise * strain * deltaTime;
                Progress += _config.ReelRate * RodSpeed * gain / _fish.Strength * deltaTime;
            }
            else
            {
                Tension -= _config.TensionFall * deltaTime;
                if (IsFishPulling)
                {
                    Progress -= _config.EscapeRate * _fish.Strength * deltaTime;
                }
            }

            Tension = Mathf.Clamp01(Tension);
            Progress = Mathf.Clamp01(Progress);
            bool slack = !reeling && Tension <= _config.SlackTension;
            _slackTime = slack ? _slackTime + deltaTime : 0f;

            if (Tension >= 1f)
            {
                Fail(LossReason.LineSnapped);
            }
            else if (Progress >= 1f)
            {
                CatchFish();
            }
            else if (Progress <= 0f || _slackTime >= _config.SlackTimeLimit)
            {
                Fail(LossReason.GotAway);
            }
        }

        private void TickPull(float deltaTime)
        {
            _timer -= deltaTime;
            if (_timer > 0f) return;

            IsFishPulling = !IsFishPulling;
            _timer = Roll(IsFishPulling ? _config.PullDuration : _config.RestDuration);
            PullChanged?.Invoke(IsFishPulling);
        }

        private void CatchFish()
        {
            FishCatch fishCatch = new FishCatch(_fish, _random(), _random() < _config.MutationChance);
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
