using EFT.UI;
using UnityEngine;
using UnityEngine.UI;

namespace EFTEffectManager
{
    internal sealed class EffectSeverityPulse : MonoBehaviour
    {
        private const float CriticalDuration = 1.4f;
        private const float MildDuration = 1.2f;
        private const float JumpDistance = 12f;
        private const float BeamWidth = 80f;
        private const float BeamGap = 8f;
        private const float BeamHeightScale = 1.9f;

        private static readonly Color CriticalBeamColor = new Color(1f, 0.12f, 0.08f, 0f);
        private static readonly Color MildBeamColor = new Color(1f, 0.82f, 0.15f, 0f);

        private static Sprite _beamSprite;

        private Image _icon;
        private RectTransform _iconRect;
        private Vector2 _basePosition;
        private Color _beamColor;
        private float _startTime;
        private float _duration;
        private bool _playing;
        private bool _slide;
        private bool _loop;

        private Image _beam;
        private RectTransform _beamRect;

        internal static void Play(EffectIcon icon, EffectSeverity severity, bool slide)
        {
            Play(icon, severity, slide, false, Time.unscaledTime);
        }

        /// Repeat the critical animation until the icon goes away
        internal static void PlayLoop(EffectIcon icon, bool slide, float startTime)
        {
            Play(icon, EffectSeverity.Critical, slide, true, startTime);
        }

        private static void Play(EffectIcon icon, EffectSeverity severity, bool slide, bool loop, float startTime)
        {
            if (icon == null || icon._icon == null || severity == EffectSeverity.None)
            {
                return;
            }

            EffectSeverityPulse pulse = icon.gameObject.GetComponent<EffectSeverityPulse>();
            if (pulse == null)
            {
                pulse = icon.gameObject.AddComponent<EffectSeverityPulse>();
            }

            pulse.Begin(icon._icon, severity, slide, loop, startTime);
        }

        internal static void Stop(EffectIcon icon)
        {
            EffectSeverityPulse pulse = icon != null ? icon.GetComponent<EffectSeverityPulse>() : null;
            if (pulse != null && pulse._playing)
            {
                pulse.Finish();
            }
        }

        private void Begin(Image icon, EffectSeverity severity, bool slide, bool loop, float startTime)
        {
            if (_playing)
            {
                Restore();
            }

            _icon = icon;
            _iconRect = icon.rectTransform;
            _basePosition = _iconRect.anchoredPosition;
            _slide = severity == EffectSeverity.Critical && slide;
            _loop = loop;
            _beamColor = severity == EffectSeverity.Critical ? CriticalBeamColor : MildBeamColor;
            _duration = severity == EffectSeverity.Critical ? CriticalDuration : MildDuration;
            _startTime = startTime;
            _playing = true;
            enabled = true;

            EnsureBeam();
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            if (_icon == null)
            {
                _playing = false;
                HideBeam();
                enabled = false;
                return;
            }

            float elapsed = Time.unscaledTime - _startTime;
            float t = _loop ? Mathf.Repeat(elapsed, _duration) / _duration : Mathf.Clamp01(elapsed / _duration);

            if (_slide)
            {
                UpdateJump(t);
            }

            UpdateBeam(t);

            if (!_loop && t >= 1f)
            {
                Finish();
            }
        }

        private void UpdateJump(float t)
        {
            _iconRect.anchoredPosition = _basePosition + new Vector2(JumpDistance * JumpOffset(t), 0f);
        }

        private void UpdateBeam(float t)
        {
            if (_beam == null)
            {
                return;
            }

            Color color = _beamColor;
            color.a = BeamAlpha(t);
            _beam.color = color;

            float grow = Mathf.Lerp(0.55f, 1.2f, EaseOutCubic(Mathf.Min(1f, t / 0.3f)));
            _beamRect.localScale = new Vector3(grow, 1f, 1f);
        }

        private void Finish()
        {
            _playing = false;
            Restore();
            enabled = false;
        }

        private void Restore()
        {
            if (_icon != null)
            {
                _iconRect.anchoredPosition = _basePosition;
            }

            HideBeam();
        }

        private void EnsureBeam()
        {
            if (_icon == null)
            {
                return;
            }

            float iconHeight = Mathf.Max(14f, _iconRect.rect.height);
            float beamHeight = iconHeight * BeamHeightScale;

            if (_beam == null)
            {
                var beamObject = new GameObject("EFTEffectManager_SeverityBeam", Il2CppTypeBridge.Components(typeof(RectTransform)))
                {
                    hideFlags = HideFlags.HideAndDontSave
                };

                _beamRect = (RectTransform)beamObject.transform;
                _beamRect.SetParent(_icon.transform, false);
                _beamRect.SetAsFirstSibling();
                _beamRect.anchorMin = new Vector2(1f, 0.5f);
                _beamRect.anchorMax = new Vector2(1f, 0.5f);
                _beamRect.pivot = new Vector2(0f, 0.5f);
                _beamRect.anchoredPosition = new Vector2(BeamGap, 0f);

                _beam = beamObject.AddComponent<Image>();
                _beam.sprite = BeamSprite;
                _beam.type = Image.Type.Simple;
                _beam.preserveAspect = false;
                _beam.raycastTarget = false;
                _beam.maskable = false;
            }

            _beamRect.sizeDelta = new Vector2(BeamWidth, beamHeight);
            _beamRect.localScale = Vector3.one;
            _beam.color = _beamColor;
            _beam.enabled = true;
        }

        private void HideBeam()
        {
            if (_beam != null)
            {
                _beam.enabled = false;
            }
        }

        private void OnEnable()
        {
            // A loop picks up again when a hidden icon comes back
            if (_playing && _loop)
            {
                EnsureBeam();
            }
        }

        private void OnDisable()
        {
            if (_playing)
            {
                _playing = _loop;
                Restore();
            }
        }

        private static float JumpOffset(float t)
        {
            const float outEnd = 0.18f;
            const float holdEnd = 0.42f;

            if (t < outEnd)
            {
                return EaseOutCubic(t / outEnd);
            }

            if (t < holdEnd)
            {
                return 1f;
            }

            return 1f - EaseInOutCubic((t - holdEnd) / (1f - holdEnd));
        }

        private static float BeamAlpha(float t)
        {
            const float peak = 0.85f;

            if (t < 0.15f)
            {
                return Mathf.Lerp(0f, peak, t / 0.15f);
            }

            if (t < 0.55f)
            {
                return Mathf.Lerp(peak, peak * 0.6f, (t - 0.15f) / 0.4f);
            }

            return Mathf.Lerp(peak * 0.6f, 0f, (t - 0.55f) / 0.45f);
        }

        private static float EaseOutCubic(float t)
        {
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }

        private static Sprite BeamSprite
        {
            get
            {
                if (_beamSprite == null)
                {
                    _beamSprite = CreateBeamSprite();
                }

                return _beamSprite;
            }
        }

        private static Sprite CreateBeamSprite()
        {
            const int width = 64;
            const int height = 16;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float normalizedY = (y + 0.5f) / height;
                float vertical = 1f - Mathf.Abs(normalizedY * 2f - 1f);
                vertical = vertical * vertical * (3f - 2f * vertical);

                for (int x = 0; x < width; x++)
                {
                    float normalizedX = (x + 0.5f) / width;
                    float horizontal = Mathf.Pow(1f - normalizedX, 1.2f);
                    byte alpha = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * vertical * horizontal), 0, 255);
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;

            return sprite;
        }
    }
}
