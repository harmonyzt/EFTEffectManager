using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EFTEffectManager
{
    /// <summary>
    /// Settings for <see cref="FastVignette"/>
    /// </summary>
    public sealed class FastVignetteOptions
    {
        /// <summary>
        /// Vignette color
        /// </summary>
        public Color Color { get; set; } = Color.black;

        /// <summary>
        /// Peak opacity of the vignette, 0..1.
        /// </summary>
        public float Strength { get; set; } = 1f;

        /// <summary>
        /// How far the vignette reaches toward the center, 0..1.
        /// </summary>
        public float Range { get; set; } = 0.85f;

        /// <summary>
        /// Lifetime in seconds, fades included
        /// </summary>
        public float Duration { get; set; } = 1f;

        /// <summary>
        /// Seconds form invisible to <see cref="Strength"/>.
        /// </summary>
        public float FadeIn { get; set; } = 0.25f;

        /// <summary>Seconds needed to go from <see cref="Strength"/> back to invisible.</summary>
        public float FadeOut { get; set; } = 0.5f;

        /// <summary>
        /// Canvas sorting order. Lower values render behind higher ones. The default is -100 (behind HUD and other stuff)
        /// </summary>
        public int SortingOrder { get; set; } = -100;

        /// <summary>
        /// Use unscaled time (default true). Set to false when the animation should follow <see cref="Time.timeScale"/>
        /// </summary>
        public bool UnscaledTime { get; set; } = true;

        internal FastVignetteOptions Snapshot() =>
            new FastVignetteOptions
            {
                Color = Color,
                Strength = Strength,
                Range = Range,
                Duration = Duration,
                FadeIn = FadeIn,
                FadeOut = FadeOut,
                SortingOrder = SortingOrder,
                UnscaledTime = UnscaledTime
            };
    }

    /// <summary>
    /// Handle to a vignette created by <see cref="FastVignette"/>
    /// </summary>
    public sealed class FastVignetteHandle
    {
        private FastVignetteInstance _instance;

        internal FastVignetteHandle(FastVignetteInstance instance)
        {
            _instance = instance;
        }

        /// <summary>
        /// True while the vignette still exists and has not been stopped.
        /// </summary>
        public bool IsAlive => _instance != null && _instance.IsAlive;

        /// <summary>
        /// Target strength, 0..1. Changing it fades toward the new value.
        /// </summary>
        public float Strength
        {
            get => _instance != null ? _instance.Strength : 0f;
            set => _instance?.SetStrength(value);
        }

        /// <summary>
        /// Current opacity.
        /// </summary>
        public float Alpha => _instance != null ? _instance.Alpha : 0f;

        /// <summary>
        /// Vignette color. Can be changed while it is alive.
        /// </summary>
        public Color Color
        {
            get => _instance != null ? _instance.Color : Color.black;
            set => _instance?.SetColor(value);
        }

        /// <summary>
        /// Vignette range, 0..1. Can be changed while it is alive.
        /// </summary>
        public float Range
        {
            get => _instance != null ? _instance.Range : 0f;
            set => _instance?.SetRange(value);
        }

        /// <summary>
        /// Fades toward the given strength 0..1.
        /// </summary>
        public void SetStrength(float strength) => _instance?.SetStrength(strength);

        /// <summary>
        /// Starts fadeng out and removes the vignette.
        /// </summary>
        public void FadeOut(float seconds = -1f) => _instance?.FadeOut(seconds);

        /// <summary>
        /// Removes the vignette immediately
        /// </summary>
        public void Stop()
        {
            FastVignetteInstance instance = _instance;
            _instance = null;
            instance?.Stop();
        }
    }

    /// <summary>
    /// Independent screen vignettes
    /// </summary>
    public static class FastVignette
    {
        /// <summary>
        /// Shows a vignette using the supplied settings. The returned handle can update or stop it.
        /// </summary>
        public static FastVignetteHandle Play(FastVignetteOptions options = null)
        {
            options = options ?? new FastVignetteOptions();
            return new FastVignetteHandle(FastVignetteInstance.Create(options.Snapshot()));
        }

        /// <summary>
        /// one-shot vignette
        /// </summary>
        public static FastVignetteHandle Play(float strength, float duration, float fadeIn = 0.25f, float fadeOut = 0.5f, Color? color = null, float range = 0.85f,
            int sortingOrder = -100)
        {
            return Play(new FastVignetteOptions
            {
                Strength = strength,
                Duration = duration,
                FadeIn = fadeIn,
                FadeOut = fadeOut,
                Color = color ?? Color.black,
                Range = range,
                SortingOrder = sortingOrder
            });
        }

        /// <summary>
        /// Creates a vignette with unlimited lifetime. Drive it with <see cref="FastVignetteHandle"/>
        /// </summary>
        public static FastVignetteHandle Create(FastVignetteOptions options = null)
        {
            FastVignetteOptions copy = (options ?? new FastVignetteOptions()).Snapshot();
            copy.Duration = float.PositiveInfinity;
            return new FastVignetteHandle(FastVignetteInstance.Create(copy));
        }

        /// <summary>
        /// Immediately removes every vignette created through this API
        /// </summary>
        public static void Clear() => FastVignetteInstance.ClearAll();
    }

    internal sealed class FastVignetteInstance : MonoBehaviour
    {
        private const int TextureSize = 256;
        private const int RangeBuckets = 100;

        private static readonly List<FastVignetteInstance> Active = new List<FastVignetteInstance>();
        private static readonly Dictionary<int, Sprite> RangeSprites = new Dictionary<int, Sprite>();

        private Image _image;
        private Color _color;
        private float _range;
        private float _strength;
        private float _alpha;
        private float _duration;
        private float _fadeIn;
        private float _fadeOut;
        private float _elapsed;
        private bool _manual;
        private bool _destroyWhenInvisible;
        private bool _unscaledTime;
        private bool _initialized;
        private bool _alive = true;

        internal bool IsAlive => _alive && this != null;

        internal float Strength => _strength;

        internal float Alpha => _alpha;

        internal Color Color => _color;

        internal float Range => _range;

        internal static FastVignetteInstance Create(FastVignetteOptions options)
        {
            GameObject root = new GameObject("EFTEffectManager_FastVignette", Il2CppTypeBridge.Components(typeof(Canvas), typeof(CanvasScaler)));
            root.layer = 5;
            DontDestroyOnLoad(root);

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = options.SortingOrder;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            GameObject imageObject = new GameObject("Vignette", Il2CppTypeBridge.Components(typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)));
            imageObject.transform.SetParent(root.transform, false);
            imageObject.layer = 5;

            RectTransform rect = (RectTransform)imageObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = imageObject.GetComponent<Image>();
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.maskable = false;

            FastVignetteInstance instance = root.AddComponent<FastVignetteInstance>();
            instance.Initialize(image, options);
            return instance;
        }

        private void Initialize(Image image, FastVignetteOptions options)
        {
            _image = image;
            _color = options.Color;
            _range = Clamp01(options.Range, 0.85f);
            _strength = Clamp01(options.Strength, 1f);
            _fadeIn = NonNegative(options.FadeIn, 0.25f);
            _fadeOut = NonNegative(options.FadeOut, 0.5f);
            _unscaledTime = options.UnscaledTime;

            _duration = options.Duration;
            if (float.IsNaN(_duration) || _duration <= 0f || float.IsPositiveInfinity(_duration))
            {
                _duration = float.PositiveInfinity;
                _manual = true;
            }

            _image.sprite = GetSprite(_range);
            ApplyAlpha();

            Active.Add(this);
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized || !_alive || _image == null)
            {
                return;
            }

            float deltaTime = _unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            if (_manual)
            {
                UpdateManual(deltaTime);
            }
            else
            {
                UpdateTimed(deltaTime);
            }

            if (_alive)
            {
                ApplyAlpha();
            }
        }

        private void UpdateManual(float deltaTime)
        {
            float fade = _strength > _alpha ? _fadeIn : _fadeOut;
            if (fade <= 0f)
            {
                _alpha = _strength;
            }
            else
            {
                _alpha = Mathf.MoveTowards(_alpha, _strength, deltaTime / fade);
            }

            if (_destroyWhenInvisible && _strength <= 0f && _alpha <= 0.0001f)
            {
                Stop();
            }
        }

        private void UpdateTimed(float deltaTime)
        {
            _elapsed += deltaTime;

            if (_elapsed >= _duration)
            {
                _alpha = 0f;
                ApplyAlpha();
                Stop();
                return;
            }

            float fadeIn = _fadeIn;
            float fadeOut = _fadeOut;
            float totalFade = fadeIn + fadeOut;
            if (totalFade > _duration)
            {
                float scale = _duration / totalFade;

                fadeIn *= scale;
                fadeOut *= scale;
            }

            if (fadeIn > 0f && _elapsed < fadeIn)
            {
                _alpha = _strength * Smooth(_elapsed / fadeIn);
            }
            else if (fadeOut > 0f && _elapsed > _duration - fadeOut)
            {
                _alpha = _strength * Smooth((_duration - _elapsed) / fadeOut);
            }
            else
            {
                _alpha = _strength;
            }
        }

        private void ApplyAlpha()
        {
            if (_image == null)
            {
                return;
            }

            Color color = _color;
            color.a = _alpha * _color.a;
            _image.color = color;
        }

        internal void SetStrength(float value)
        {
            if (!_alive)
            {
                return;
            }

            _strength = Clamp01(value, 0f);

            if (_manual && ((_strength > _alpha && _fadeIn <= 0f) || (_strength < _alpha && _fadeOut <= 0f)))
            {
                _alpha = _strength;
                ApplyAlpha();
            }
        }

        internal void SetColor(Color color)
        {
            if (!_alive)
            {
                return;
            }

            _color = color;
            ApplyAlpha();
        }

        internal void SetRange(float range)
        {
            if (!_alive)
            {
                return;
            }

            _range = Clamp01(range, 0.85f);
            if (_image != null)
            {
                _image.sprite = GetSprite(_range);
            }
        }

        internal void FadeOut(float seconds = -1f)
        {
            if (!_alive)
            {
                return;
            }

            _manual = true;
            _strength = 0f;
            _destroyWhenInvisible = true;

            if (seconds >= 0f)
            {
                _fadeOut = seconds;
            }

            if (_fadeOut <= 0f)
            {
                _alpha = 0f;
                ApplyAlpha();
                Stop();
            }
        }

        internal void Stop()
        {
            if (!_alive)
            {
                return;
            }

            _alive = false;
            Active.Remove(this);
            Destroy(gameObject);
            _image = null;
        }

        private void OnDestroy()
        {
            _alive = false;
            Active.Remove(this);
            _image = null;
        }

        internal static void ClearAll()
        {
            if (Active.Count == 0)
            {
                return;
            }

            FastVignetteInstance[] instances = Active.ToArray();
            for (int i = 0; i < instances.Length; i++)
            {
                instances[i]?.Stop();
            }
        }

        private static Sprite GetSprite(float range)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(Clamp01(range, 0.85f) * RangeBuckets), 0, RangeBuckets);
            if (RangeSprites.TryGetValue(key, out Sprite sprite) && sprite != null)
            {
                return sprite;
            }

            sprite = CreateSprite(key / (float)RangeBuckets);
            RangeSprites[key] = sprite;

            return sprite;
        }

        private static Sprite CreateSprite(float range)
        {
            Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                name = "EFTEffectManager_FastVignetteTexture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontUnloadUnusedAsset
            };

            float inner = Mathf.Lerp(0.95f, 0.05f, range);
            float outer = Mathf.Lerp(0.95f, 1f, range);

            Color32[] pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            {
                float normalizedY = (y + 0.5f) / TextureSize * 2f - 1f;
                for (int x = 0; x < TextureSize; x++)
                {
                    float normalizedX = (x + 0.5f) / TextureSize * 2f - 1f;
                    float radius = Mathf.Sqrt(normalizedX * normalizedX + normalizedY * normalizedY) / 1.41421356f;
                    byte alpha = (byte)Mathf.RoundToInt(Smooth(Mathf.InverseLerp(inner, outer, radius)) * 255f);
                    pixels[y * TextureSize + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = "EFTEffectManager_FastVignetteSprite";
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;

            return sprite;
        }

        private static float Clamp01(float value, float fallback)
        {
            return float.IsNaN(value) ? fallback : Mathf.Clamp01(value);
        }

        private static float NonNegative(float value, float fallback)
        {
            return float.IsNaN(value) || value < 0f ? fallback : value;
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);

            return t * t * (3f - 2f * t);
        }
    }
}
