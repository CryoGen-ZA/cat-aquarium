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
        private const int TextureSize = 512;
        private const int BackdropWidth = 256;
        private const float BackdropFade = 0.4f;
        private const float BackdropAlpha = 0.75f;
        private const float ModelLength = 1.2f;
        private const float TurnDegreesPerSecond = 60f;
        private const float Tilt = 12f;
        private const float CameraDistance = 3f;
        private static readonly Vector3 RigPosition = new Vector3(0f, 10000f, 0f);

        private readonly VisualElement _banner;
        private readonly Label _title;
        private readonly Label _detail;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly GameObject _rig;
        private readonly Camera _camera;
        private readonly Transform _fish;
        private readonly RenderTexture _texture;
        private readonly Texture2D _backdrop;
        private IVisualElementScheduledItem _hide;
        private IVisualElementScheduledItem _reveal;
        private float _angle;

        public CatchBanner(VisualElement root)
        {
            _banner = root.Q("catchBanner");
            _title = root.Q<Label>("catchTitle");
            _detail = root.Q<Label>("catchDetail");

            _texture = new RenderTexture(TextureSize, TextureSize, 16, RenderTextureFormat.ARGB32);
            _rig = new GameObject("CatchBannerRig") { hideFlags = HideFlags.HideAndDontSave };
            _rig.transform.position = RigPosition;

            GameObject cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(_rig.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -CameraDistance);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.fieldOfView = 30f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = CameraDistance + 2f;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.depth = -50f;
            _camera.targetTexture = _texture;
            _camera.enabled = false;

            GameObject lightObject = new GameObject("Light");
            lightObject.transform.SetParent(_rig.transform, false);
            lightObject.transform.localPosition = new Vector3(1f, 1.5f, -2f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 8f;
            light.intensity = 3f;
            light.shadows = LightShadows.None;

            _fish = new GameObject("Fish").transform;
            _fish.SetParent(_rig.transform, false);
            AddPlaceholder(_fish);

            _backdrop = CreateBackdrop();
            _banner.style.backgroundImage = Background.FromTexture2D(_backdrop);
            _banner.Q("catchModel").style.backgroundImage = Background.FromRenderTexture(_texture);
        }

        /// Whether the banner is on screen.
        public bool Visible => _camera != null && _camera.enabled;

        /// Announces a catch, replacing any banner already showing.
        public void Show(FishCatch fishCatch)
        {
            _title.text = $"You caught a {fishCatch.Species.DisplayName}!";
            string rare = fishCatch.Mutated ? "Rare   " : string.Empty;
            _detail.text = $"{rare}{fishCatch.Multiplier:0.00}x";

            FishLook.Dress(_fish, fishCatch.Species, fishCatch.Mutated, ModelLength, _block);
            _angle = 0f;
            _camera.enabled = true;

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
            if (!Visible) return;

            _angle = (_angle + TurnDegreesPerSecond * deltaTime) % 360f;
            _fish.localRotation = Quaternion.Euler(Tilt, _angle, 0f);
        }

        /// Frees the camera and texture.
        public void Dispose()
        {
            _hide?.Pause();
            _reveal?.Pause();
            Object.Destroy(_rig);
            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
            Object.Destroy(_backdrop);
        }

        private void Hide()
        {
            _banner.RemoveFromClassList(ShownClass);
            _reveal = _banner.schedule.Execute(() =>
            {
                _banner.AddToClassList(HiddenClass);
                _camera.enabled = false;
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

        // A species with no model of its own is drawn as this plain shape, tinted by FishLook.
        private static void AddPlaceholder(Transform fish)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(body.GetComponent<Collider>());
            body.name = "Body";
            body.transform.SetParent(fish, false);
            body.transform.localScale = new Vector3(ModelLength, 0.5f, 0.3f);
        }
    }
}
