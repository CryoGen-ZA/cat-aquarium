using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Fishing
{
    /// Shows prompts, cast power, line tension and catch results.
    public class FishingHud : MonoBehaviour
    {
        [SerializeField] private FishingController fishing;
        [SerializeField] private PlayerFishBucket bucket;
        [SerializeField] private UIDocument document;
        [SerializeField] private Color safeColour = new Color(0.35f, 0.8f, 0.35f);
        [SerializeField] private Color warnColour = new Color(0.95f, 0.8f, 0.2f);
        [SerializeField] private Color dangerColour = new Color(0.9f, 0.25f, 0.2f);

        private Label _prompt;
        private Label _message;
        private Label _bucketCount;
        private VisualElement _powerBar;
        private VisualElement _powerFill;
        private VisualElement _reelBars;
        private VisualElement _tensionFill;
        private bool _shownTired;
        private CatchBanner _catchBanner;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            _prompt = root.Q<Label>("fishingPrompt");
            _message = root.Q<Label>("message");
            _bucketCount = root.Q<Label>("bucketCount");
            _powerBar = root.Q("powerBar");
            _powerFill = root.Q("powerFill");
            _reelBars = root.Q("reelBars");
            _tensionFill = root.Q("tensionFill");
            fishing.StateChanged += OnStateChanged;
            fishing.PullChanged += OnPullChanged;
            fishing.Caught += OnCaught;
            fishing.Lost += OnLost;
            bucket.Changed += OnBucketChanged;
            fishing.CanFishChanged += ShowPrompt;
            _catchBanner = new CatchBanner(root);
            _message.text = string.Empty;
            OnStateChanged(fishing.State);
            OnBucketChanged();
        }

        private void Update()
        {
            _catchBanner.Tick(Time.deltaTime);
            if (fishing.State == FishingState.Charging)
            {
                SetFill(_powerFill, fishing.CastCharge);
            }
            else if (fishing.State == FishingState.Reeling)
            {
                SetFill(_tensionFill, fishing.Tension);
                if (fishing.IsFishTired != _shownTired)
                {
                    _shownTired = fishing.IsFishTired;
                    ShowPrompt();
                }
                _tensionFill.style.backgroundColor = TensionColour(fishing.Tension);
            }
        }

        private void OnDisable()
        {
            fishing.StateChanged -= OnStateChanged;
            fishing.PullChanged -= OnPullChanged;
            fishing.Caught -= OnCaught;
            fishing.Lost -= OnLost;
            bucket.Changed -= OnBucketChanged;
            fishing.CanFishChanged -= ShowPrompt;
            _catchBanner.Dispose();
            _catchBanner = null;
        }

        // Green, then yellow, then red: a straight green-to-red blend turns muddy in the middle.
        private Color TensionColour(float tension)
        {
            return tension < 0.5f
                ? Color.Lerp(safeColour, warnColour, tension * 2f)
                : Color.Lerp(warnColour, dangerColour, tension * 2f - 1f);
        }

        private static void SetFill(VisualElement fill, float amount)
        {
            fill.style.width = Length.Percent(amount * 100f);
        }

        private void OnStateChanged(FishingState state)
        {
            _powerBar.EnableInClassList("hidden", state != FishingState.Charging);
            _reelBars.EnableInClassList("hidden", state != FishingState.Reeling);
            if (state == FishingState.Charging)
            {
                _message.text = string.Empty;
                SetFill(_powerFill, 0f);
            }

            ShowPrompt();
        }

        private void ShowPrompt()
        {
            _prompt.text = fishing.CanFish ? PromptFor(fishing.State) : string.Empty;
        }

        private string PromptFor(FishingState state)
        {
            switch (state)
            {
                case FishingState.Idle:
                    return bucket.IsFull
                        ? "Bucket full! Press {Menu} to release a fish"
                        : "Hold {cast} to cast   ({Menu}: bucket)";
                case FishingState.Charging: return "Release to cast    •    Aim for ripples for a faster bite";
                case FishingState.Waiting:
                    HotspotHit hit = fishing.Hit;
                    if (hit == HotspotHit.None) return "Waiting for a bite... ({cast} to reel in)";
                    bool centre = (hit & HotspotHit.Centre) != 0;
                    if ((hit & HotspotHit.Golden) != 0)
                    {
                        return centre ? "Golden bullseye! Quality and mutation boost" : "Gold! Better mutation chance";
                    }

                    return centre ? "Bullseye! Higher quality" : "In the ripples! Faster bite";
                case FishingState.Bite: return "BITE! {Cast} now!";
                case FishingState.Reeling:
                    return fishing.IsFishTired
                        ? "The fish is tired! Hold to reel it in!"
                        : "Lean left or right against the fish's pull (move or look) to tire it out";
                default: return string.Empty;
            }
        }

        private void OnPullChanged(bool pulling)
        {
            if (fishing.State != FishingState.Reeling) return;

            ShowPrompt();
        }

        private void OnCaught(FishCatch fishCatch)
        {
            _message.text = string.Empty;
            _catchBanner.Show(fishCatch);
        }

        private void OnBucketChanged()
        {
            _bucketCount.text = $"Bucket: {bucket.Count}/{bucket.Capacity}";
            ShowPrompt();
        }

        private void OnLost(LossReason reason)
        {
            switch (reason)
            {
                case LossReason.HitGround: _message.text = "Cast into the water."; break;
                case LossReason.MissedBite: _message.text = "Too slow, the fish left."; break;
                case LossReason.LineSnapped: _message.text = "The line snapped!"; break;
                case LossReason.TooFar: _message.text = "You walked too far from your line."; break;
                case LossReason.TooClose: _message.text = "Cast farther out."; break;
            }
        }
    }
}
