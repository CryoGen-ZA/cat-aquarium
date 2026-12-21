using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Fishing
{
    /// <summary>
    /// A banner in the middle of the screen announcing a catch, with the fish turning slowly beside the text. The fish
    /// is drawn by a small camera far from the world and shown through a render texture.
    /// </summary>
    public sealed class CatchBanner
    {
        private const string ShownClass = "catch-banner--shown";
        private const string HiddenClass = "hidden";
        private const int ShowMilliseconds = 3500;
        private const int FadeMilliseconds = 350;
        private static readonly Vector3 RigPosition = new Vector3(0f, 10000f, 0f);

        private readonly VisualElement _banner;
        private readonly Label _title;
        private readonly Label _detail;
        private readonly FishPreview _fish;
        private IVisualElementScheduledItem _hide;
        private IVisualElementScheduledItem _reveal;

        public CatchBanner(VisualElement root)
        {
            _banner = root.Q("catchBanner");
            _title = root.Q<Label>("catchTitle");
            _detail = root.Q<Label>("catchDetail");

            _fish = new FishPreview("CatchBannerRig", RigPosition);

            _banner.Q("catchModel").style.backgroundImage = Background.FromRenderTexture(_fish.Texture);
        }

        /// Whether the banner is on screen.
        public bool Visible => _fish.Active;

        /// Announces a catch, replacing any banner already showing.
        public void Show(FishCatch fishCatch)
        {
            _title.text = fishCatch.Species.DisplayName;
            string rare = fishCatch.Mutated ? "Rare   " : string.Empty;
            _detail.text = $"{rare}Quality   {fishCatch.Multiplier:0.00}×";

            _fish.Show(fishCatch.Species, fishCatch.Mutated);

            _hide?.Pause();
            _reveal?.Pause();
            _banner.RemoveFromClassList(HiddenClass);
            _reveal = _banner.schedule.Execute(() => _banner.AddToClassList(ShownClass));
            _reveal.ExecuteLater(30);
            _hide = _banner.schedule.Execute(Hide);
            _hide.ExecuteLater(ShowMilliseconds);
        }

        /// Turns the fish; call every frame.
        public void Tick(float deltaTime)
        {
            _fish.Tick(deltaTime);
        }

        /// Frees the camera and texture.
        public void Dispose()
        {
            _hide?.Pause();
            _reveal?.Pause();
            _fish.Dispose();
        }

        private void Hide()
        {
            _banner.RemoveFromClassList(ShownClass);
            _reveal = _banner.schedule.Execute(() =>
            {
                _banner.AddToClassList(HiddenClass);
                _fish.Active = false;
            });
            _reveal.ExecuteLater(FadeMilliseconds);
        }
    }
}
