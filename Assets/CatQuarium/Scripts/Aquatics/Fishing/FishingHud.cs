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
        private VisualElement _pullArrow;
        private bool _shownTired;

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
            _pullArrow = root.Q("pullArrow");
            fishing.StateChanged += OnStateChanged;
            fishing.PullChanged += OnPullChanged;
            fishing.Caught += OnCaught;
            fishing.Lost += OnLost;
            bucket.Changed += OnBucketChanged;
            fishing.CanFishChanged += ShowPrompt;
            _message.text = string.Empty;
            OnStateChanged(fishing.State);
            OnBucketChanged();
        }

        private void Update()
        {
            if (fishing.State == FishingState.Charging)
            {
                SetFill(_powerFill, fishing.CastCharge);
            }
            else if (fishing.State == FishingState.Reeling)
            {
                SetFill(_tensionFill, fishing.Tension);
                ShowPullArrow();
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
        }

        // The arrow shows only while the fish pulls. Screen y runs downwards, so the angle is negated.
        private void ShowPullArrow()
        {
            bool show = fishing.IsFishPulling && !fishing.IsFishTired;
            _pullArrow.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show)
            {
                _pullArrow.style.rotate = new Rotate(new Angle(-fishing.PullAngle * Mathf.Rad2Deg, AngleUnit.Degree));
            }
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
                        ? "Bucket full! Press Tab to release a fish"
                        : "Hold left click to cast   (Tab: bucket)";
                case FishingState.Charging: return "Release to cast";
                case FishingState.Waiting: return "Waiting for a bite... (click to reel in)";
                case FishingState.Bite: return "BITE! Click now!";
                case FishingState.Reeling:
                    return fishing.IsFishTired
                        ? "The fish is tired! Hold to reel it in!"
                        : "Lean away from the fish's pull (move or look) to tire it out";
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
            string rare = fishCatch.Mutated ? "rare " : string.Empty;
            _message.text = $"You caught a {rare}{fishCatch.Species.DisplayName} ({fishCatch.Multiplier:0.00}x)!";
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
