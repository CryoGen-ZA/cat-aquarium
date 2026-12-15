using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// <summary>
    /// A fish turning slowly in front of its own small camera, far from the world, drawn to a texture for the screen.
    /// Each one needs a place of its own, well apart from the others.
    /// </summary>
    public sealed class FishPreview
    {
        private const int TextureSize = 512;
        private const float ModelLength = 1.2f;
        private const float TurnDegreesPerSecond = 60f;
        private const float Tilt = 12f;
        private const float CameraDistance = 3f;

        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly GameObject _rig;
        private readonly Camera _camera;
        private readonly Transform _fish;
        private float _angle;

        public RenderTexture Texture { get; }

        /// Whether it is being drawn.
        public bool Active
        {
            get => _camera != null && _camera.enabled;
            set
            {
                if (_camera != null)
                {
                    _camera.enabled = value;
                }
            }
        }

        public FishPreview(string name, Vector3 position)
        {
            Texture = new RenderTexture(TextureSize, TextureSize, 16, RenderTextureFormat.ARGB32);
            _rig = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            _rig.transform.position = position;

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
            _camera.targetTexture = Texture;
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
        }

        /// Changes which fish is drawn, and starts drawing it.
        public void Show(FishSO species, bool mutated)
        {
            FishLook.Dress(_fish, species, mutated, ModelLength, _block);
            _angle = 0f;
            Active = true;
        }

        /// Turns the fish; call every frame.
        public void Tick(float deltaTime)
        {
            if (!Active) return;

            _angle = (_angle + TurnDegreesPerSecond * deltaTime) % 360f;
            _fish.localRotation = Quaternion.Euler(Tilt, _angle, 0f);
        }

        /// Frees the camera and texture.
        public void Dispose()
        {
            Object.Destroy(_rig);
            _camera.targetTexture = null;
            Texture.Release();
            Object.Destroy(Texture);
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
