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
        private const int BackdropWidth = 256;
        private const float BackdropFade = 0.4f;
        private const float BackdropAlpha = 0.75f;
        private static readonly Vector3 RigPosition = new Vector3(0f, 10000f, 0f);

        private readonly VisualElement _banner;
        private readonly Label _title;
        private readonly Label _detail;
        private readonly FishPreview _fish;
        private readonly Texture2D _backdrop;
        private IVisualElementScheduledItem _hide;
        private IVisualElementScheduledItem _reveal;

        public CatchBanner(VisualElement root)
        {
            _banner = root.Q("catchBanner");
            _title = root.Q<Label>("catchTitle");
            _detail = root.Q<Label>("catchDetail");

            _fish = new FishPreview("CatchBannerRig", RigPosition);

            _backdrop = CreateBackdrop();
            _banner.style.backgroundImage = Background.FromTexture2D(_backdrop);
            _banner.Q("catchModel").style.backgroundImage = Background.FromRenderTexture(_fish.Texture);
        }

        /// Whether the banner is on screen.
        public bool Visible => _fish.Active;

        /// Announces a catch, replacing any banner already showing.
        public void Show(FishCatch fishCatch)
        {
            _title.text = $"You caught a {fishCatch.Species.DisplayName}!";
            string rare = fishCatch.Mutated ? "Rare   " : string.Empty;
            _detail.text = $"{rare}{fishCatch.Multiplier:0.00}x";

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
            Object.Destroy(_backdrop);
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

        // Dark in the middle, clear at the left and right edges, so the banner has no visible border.
        private static Texture2D CreateBackdrop()
        {
            Texture2D backdrop = new Texture2D(BackdropWidth, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            for (int x = 0; x < BackdropWidth; x++)
            {
                float edge = Mathf.Min(x, BackdropWidth - 1 - x) / (BackdropWidth * BackdropFade);
                float alpha = BackdropAlpha * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge));
                backdrop.SetPixel(x, 0, new Color(0.04f, 0.1f, 0.16f, alpha));
            }

            backdrop.Apply();
            return backdrop;
        }
    }
}
