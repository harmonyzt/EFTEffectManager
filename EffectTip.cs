using System;
using EFT.HealthSystem;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace EFTEffectManager
{
    internal sealed class EffectTip : SimpleBuffDescription
    {
        private IHealthEffect _effect;
        private EffectOptions _options;
        private bool _providerErrorLogged;
        
        public EffectTip(IntPtr pointer) : base(pointer)
        {
        }

        internal static EffectTip Create(IHealthEffect effect, EffectOptions options)
        {
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<EffectTip>())
            {
                ClassInjector.RegisterTypeInIl2Cpp<EffectTip>();
            }

            var tip = new EffectTip(ClassInjector.DerivedConstructorPointer<EffectTip>());
            ClassInjector.DerivedConstructorBody(tip);

            // Fill the managed state first
            tip._effect = effect;
            tip._options = options;

            // Match the native construction path for injected objects
            ClassInjector.RunNativeBaseConstructor(tip);

            // EffectIcon skips entries whose Text is null/empty so keep placeholder
            tip.Text = string.IsNullOrEmpty(options.Description) ? " " : options.Description;

            return tip;
        }

        public override string NameDisplay
        {
            get
            {
                Func<IHealthEffect, string> provider = _options.DescriptionProvider;
                if (provider == null)
                {
                    return WithColor(_options.Description ?? string.Empty);
                }

                try
                {
                    string text = provider(_effect);

                    return WithColor(string.IsNullOrEmpty(text) ? _options.Description ?? string.Empty : text);
                }
                catch (Exception e)
                {
                    if (!_providerErrorLogged)
                    {
                        _providerErrorLogged = true;
                        EffectsManager.Log.LogError($"EFTEffectManager: description provider for '{_effect?.GetType().Name}' failed: {e}");
                    }

                    return WithColor(_options.Description ?? string.Empty);
                }
            }
        }

        private string WithColor(string text)
        {
            return _options.DescriptionColor.HasValue ? EffectsManager.Colorize(text, _options.DescriptionColor.Value) : text;
        }

        public override int TimeLeft
        {
            get
            {
                try
                {
                    float left = _effect.TimeLeft;
                    if (left <= 0f)
                    {
                        return 0;
                    }

                    if (float.IsInfinity(left) || left >= int.MaxValue)
                    {
                        return int.MaxValue;
                    }

                    return Mathf.RoundToInt(left);
                }
                catch
                {
                    return 0;
                }
            }
        }
    }
}
