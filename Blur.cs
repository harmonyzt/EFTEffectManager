using System.Collections.Generic;
using UnityEngine;

namespace EFTEffectManager
{
    public sealed class BlurOptions
    {
        /// <summary>
        /// Maximum opacity of the blur, 0..1.
        /// </summary>
        public float Strength { get; set; } = 1f;

        /// <summary>
        /// How far the blurred area reaches toward the center, 0..1.
        /// Ignored by <see cref="BlurScreen"/>
        /// </summary>
        public float Range { get; set; } = 0.85f;

        /// <summary>
        /// Blur radius, 0..1. 0 is a light blur, 1 is a strong blur.
        /// </summary>
        public float BlurSize { get; set; } = 0.5f;

        /// <summary>
        /// Total lifetime in seconds, fades included.
        /// Use 0 for a blur that stays until you call <see cref="BlurHandle.Stop"/> or <see cref="BlurHandle.FadeOut"/>.
        /// </summary>
        public float Duration { get; set; } = 1f;

        /// <summary>
        /// Seconds to fade in to <see cref="Strength"/>.
        /// </summary>
        public float FadeIn { get; set; } = 0.25f;

        /// <summary>
        /// Seconds to fade out from <see cref="Strength"/> back to invisible.
        /// </summary>
        public float FadeOut { get; set; } = 0.5f;

        /// <summary>
        /// Tint multiplied into the blurred space.
        /// </summary>
        public Color Color { get; set; } = Color.white;

        /// <summary>
        /// Unscaled time. Set to false when the fade should follow <see cref="Time.timeScale"/>.
        /// </summary>
        public bool UnscaledTime { get; set; } = true;

        internal BlurOptions Snapshot() =>
            new BlurOptions
            {
                Strength = Strength,
                Range = Range,
                BlurSize = BlurSize,
                Duration = Duration,
                FadeIn = FadeIn,
                FadeOut = FadeOut,
                Color = Color,
                UnscaledTime = UnscaledTime
            };
    }

    /// <summary>
    /// Handle to a live blur created by <see cref="BlurEdges"/> or <see cref="BlurScreen"/>
    /// </summary>
    public sealed class BlurHandle
    {
        private BlurInstance _instance;

        internal BlurHandle(BlurInstance instance)
        {
            _instance = instance;
        }

        /// <summary>
        /// True while the blur still exists and has not been stopped
        /// </summary>
        public bool IsAlive => _instance != null && _instance.IsAlive;

        /// <summary>
        /// Target strength, 0..1. Changing it fades toward the new value
        /// </summary>
        public float Strength
        {
            get => _instance != null ? _instance.Strength : 0f;
            set => _instance?.SetStrength(value);
        }

        /// <summary>
        /// Current animated opacity
        /// </summary>
        public float Alpha => _instance != null ? _instance.Alpha : 0f;

        /// <summary>
        /// How far an edge blur reaches toward the center, 0..1. Does nothing for <see cref="BlurScreen"/>.
        /// </summary>
        public float Range
        {
            get => _instance != null ? _instance.Range : 0f;
            set => _instance?.SetRange(value);
        }

        /// <summary>
        /// Blur radius, 0..1. Can be changed while it is alive.
        /// </summary>
        public float BlurSize
        {
            get => _instance != null ? _instance.BlurSize : 0f;
            set => _instance?.SetBlurSize(value);
        }

        /// <summary>
        /// Tint of the blurred image. Can be changed while it is alive.
        /// </summary>
        public Color Color
        {
            get => _instance != null ? _instance.Color : Color.white;
            set => _instance?.SetColor(value);
        }

        /// <summary>
        /// Fades toward the given strength, 0..1. Can be changed while it is alive.
        /// </summary>
        public void SetStrength(float strength) => _instance?.SetStrength(strength);

        /// <summary>
        /// Fade out and remove the blur when it is invisible.
        /// </summary>
        public void FadeOut(float seconds = -1f) => _instance?.FadeOut(seconds);

        /// <summary>
        /// Removes the blur instantly.
        /// </summary>
        public void Stop()
        {
            BlurInstance instance = _instance;
            _instance = null;
            instance?.Stop();
        }
    }

    /// <summary>
    /// Blurs the edges of the screen
    /// </summary>
    public static class BlurEdges
    {
        public static BlurHandle Play(BlurOptions options = null)
        {
            BlurOptions copy = (options ?? new BlurOptions()).Snapshot();
            return new BlurHandle(BlurInstance.Create(copy, fullScreen: false));
        }

        public static BlurHandle Play(float strength, float duration, float fadeIn = 0.25f, float fadeOut = 0.5f, float blurSize = 0.5f, float range = 0.85f)
        {
            return Play(new BlurOptions
            {
                Strength = strength,
                Duration = duration,
                FadeIn = fadeIn,
                FadeOut = fadeOut,
                BlurSize = blurSize,
                Range = range
            });
        }

        /// <summary>
        /// Create a blur with an unlimited lifetime. Drive it with <see cref="BlurHandle"/> 
        /// </summary>
        public static BlurHandle Create(BlurOptions options = null)
        {
            BlurOptions copy = (options ?? new BlurOptions()).Snapshot();
            copy.Duration = float.PositiveInfinity;
            return Play(copy);
        }

        /// <summary>
        /// Instantly remove every edge blur
        /// </summary>
        public static void Clear() => BlurInstance.Clear(fullScreen: false);
    }

    /// <summary>
    /// Blurs the entire screen
    /// </summary>
    public static class BlurScreen
    {
        /// <summary>
        /// The returned handle can update or stop it
        /// </summary>
        public static BlurHandle Play(BlurOptions options = null)
        {
            BlurOptions copy = (options ?? new BlurOptions()).Snapshot();
            return new BlurHandle(BlurInstance.Create(copy, fullScreen: true));
        }

        /// <summary>
        /// One-shot blur
        /// </summary>
        public static BlurHandle Play(float strength, float duration, float fadeIn = 0.25f, float fadeOut = 0.5f, float blurSize = 0.5f)
        {
            return Play(new BlurOptions
            {
                Strength = strength,
                Duration = duration,
                FadeIn = fadeIn,
                FadeOut = fadeOut,
                BlurSize = blurSize
            });
        }

        /// <summary>
        /// Creates a blur with an unlimited time. Drive with <see cref="BlurHandle"/>
        /// </summary>
        public static BlurHandle Create(BlurOptions options = null)
        {
            BlurOptions copy = (options ?? new BlurOptions()).Snapshot();
            copy.Duration = float.PositiveInfinity;

            return Play(copy);
        }

        /// <summary>
        /// Instantly remove every blur
        /// </summary>
        public static void Clear() => BlurInstance.Clear(fullScreen: true);
    }

    internal sealed class BlurInstance : MonoBehaviour
    {
        private static readonly List<BlurInstance> Active = new List<BlurInstance>();

        private bool _fullScreen;
        private Color _color;
        private float _range;
        private float _blurSize;
        private float _strength;
        private float _alpha;
        private float _duration;
        private float _fadeIn;
        private float _fadeOut;
        private float _elapsed;
        private bool _manual;
        private bool _destroyWhenInvisible;
        private bool _unscaledTime;
        private bool _alive = true;
        private static bool _reportedRequest;

        internal static bool AnyActive => Active.Count > 0;

        internal bool IsAlive => _alive && this != null;

        internal bool IsVisible => _alive && _alpha > 0.0001f;

        internal float Strength => _strength;

        internal float Alpha => _alpha;

        internal float Range => _range;

        internal float BlurSize => _blurSize;

        internal Color Color => _color;

        internal Mesh Mesh { get; private set; }

        internal Color[] Colors { get; private set; }

        internal static BlurInstance Create(BlurOptions options, bool fullScreen)
        {
            GameObject root = new GameObject("EFTEffectManager_Blur");
            DontDestroyOnLoad(root);

            BlurInstance instance = root.AddComponent<BlurInstance>();
            instance.Initialize(options, fullScreen);
            return instance;
        }

        internal static IReadOnlyList<BlurInstance> ActiveBlurs => Active;

        internal static bool AnyVisible
        {
            get
            {
                foreach (BlurInstance blur in Active)
                {
                    if (blur.IsVisible)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private void Initialize(BlurOptions options, bool fullScreen)
        {
            _fullScreen = fullScreen;
            _color = options.Color;
            _range = Clamp01(options.Range, 0.85f);
            _blurSize = Clamp01(options.BlurSize, 0.5f);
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

            Mesh = BlurMesh.Create(out int vertexCount);
            Colors = new Color[vertexCount];
            ApplyMeshColors();

            Active.Add(this);

            if (!_reportedRequest)
            {
                _reportedRequest = true;

                // EffectsManager.Log.LogInfo("EFTEffectManager: a blur effect was created.");
            }
        }

        private void Update()
        {
            if (!_alive)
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
                Stop();
                return;
            }

            float fadeIn = _fadeIn;
            float fadeOut = _fadeOut;
            float totalFade = fadeIn + fadeOut;
            if (totalFade > _duration)
            {
                // Keep the envelope valid if somebody asked for a shorter duration than its fade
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
            }
        }

        internal void SetColor(Color color)
        {
            if (!_alive)
            {
                return;
            }

            _color = color;
        }

        internal void SetRange(float range)
        {
            if (!_alive)
            {
                return;
            }

            range = Clamp01(range, 0.85f);
            if (Mathf.Approximately(range, _range))
            {
                return;
            }

            _range = range;
            if (!_fullScreen)
            {
                ApplyMeshColors();
            }
        }

        private void ApplyMeshColors()
        {
            if (_fullScreen)
            {
                BlurMesh.SetFullScreen(Colors);
            }
            else
            {
                BlurMesh.SetEdges(Colors, _range);
            }

            Mesh.colors = Colors;
        }

        internal void SetBlurSize(float size)
        {
            if (!_alive)
            {
                return;
            }

            _blurSize = Clamp01(size, 0.5f);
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
        }

        private void OnDestroy()
        {
            _alive = false;
            Active.Remove(this);

            if (Mesh != null)
            {
                Destroy(Mesh);
            }
        }

        internal static void Clear(bool fullScreen)
        {
            foreach (BlurInstance instance in Active.ToArray())
            {
                if (instance._fullScreen == fullScreen)
                {
                    instance.Stop();
                }
            }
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
