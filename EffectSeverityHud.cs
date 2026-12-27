using System;
using System.Collections.Generic;
using EFT;
using EFT.HealthSystem;
using EFT.UI;
using UnityEngine;

namespace EFTEffectManager
{
    public static class EffectSeverityHud
    {
        private static readonly HashSet<Type> Announced = new HashSet<Type>();
        private static readonly Dictionary<Type, List<EffectIcon>> Icons = new Dictionary<Type, List<EffectIcon>>();
        private static readonly Dictionary<EffectIcon, Type> IconTypes = new Dictionary<EffectIcon, Type>();
        private static readonly Dictionary<Type, PendingAnnouncement> Pending = new Dictionary<Type, PendingAnnouncement>();
        private static readonly Dictionary<Type, PlayingAnnouncement> Playing = new Dictionary<Type, PlayingAnnouncement>();
        private static readonly Dictionary<Type, LoopState> Loops = new Dictionary<Type, LoopState>();
        private static CharacterHealthPanel _panel;

        private struct PendingAnnouncement
        {
            public EffectSeverity Severity;
            public bool Slide;
        }

        private struct PlayingAnnouncement
        {
            public EffectSeverity Severity;
            public bool Slide;
            public float StartTime;
        }

        private struct LoopState
        {
            public bool Slide;
            public float StartTime;
        }

        /// <summary>
        /// Plays a severity animation on the HUD icon of <paramref name="effect"/>.
        /// Returns false for a null effect or <see cref="EffectSeverity.None"/>, returns true when the animation played or was queued.
        /// </summary>
        public static bool Announce(IHealthEffect effect, EffectSeverity severity, bool slide = true)
        {
            return Announce(Il2CppTypeBridge.ToManaged(effect?.Type), severity, slide);
        }

        /// <summary>
        /// Plays a severity animation on the HUD icon.
        /// See <see cref="Announce(IHealthEffect, EffectSeverity, bool)"/>
        /// </summary>
        public static bool Announce(Type effectInterfaceType, EffectSeverity severity, bool slide = true)
        {
            if (effectInterfaceType == null || severity == EffectSeverity.None)
            {
                return false;
            }

            // Already animating non-stop
            if (IsLooping(effectInterfaceType))
            {
                ShowPanel(_panel, EffectSeverity.Critical);
                return true;
            }

            if (TryPlay(effectInterfaceType, severity, slide))
            {
                Announced.Add(effectInterfaceType);
                ShowPanel(_panel, severity);
                return true;
            }

            // The effect may still be waiting for its HUD icon
            Pending[effectInterfaceType] = new PendingAnnouncement
            {
                Severity = severity,
                Slide = slide
            };

            ShowPanel(_panel, severity);
            return true;
        }

        /// <summary>
        /// Repeats the critical animation on the effect's HUD icon until <see cref="StopLoop(Type)"/> is called or the effect is removed.
        /// </summary>
        public static bool StartLoop(IHealthEffect effect, bool slide = true)
        {
            return StartLoop(Il2CppTypeBridge.ToManaged(effect?.Type), slide);
        }

        /// <summary>See <see cref="StartLoop(IHealthEffect, bool)"/>.</summary>
        public static bool StartLoop(Type effectInterfaceType, bool slide = true)
        {
            if (effectInterfaceType == null)
            {
                return false;
            }

            Pending.Remove(effectInterfaceType);
            Playing.Remove(effectInterfaceType);
            
            Loops[effectInterfaceType] = new LoopState
            {
                Slide = slide,
                StartTime = Time.unscaledTime
            };

            if (Icons.TryGetValue(effectInterfaceType, out List<EffectIcon> icons))
            {
                foreach (EffectIcon icon in icons)
                {
                    TryPlayLoop(effectInterfaceType, icon);
                }
            }

            ShowPanel(_panel, EffectSeverity.Critical);
            return true;
        }

        /// <summary>
        /// Stops a loop started with <see cref="StartLoop(IHealthEffect, bool)"/>. Effects with <see cref="EffectOptions.SeverityLoop"/> keep looping
        /// </summary>
        public static void StopLoop(IHealthEffect effect)
        {
            StopLoop(Il2CppTypeBridge.ToManaged(effect?.Type));
        }

        /// <summary>See <see cref="StopLoop(IHealthEffect)"/>.</summary>
        public static void StopLoop(Type effectInterfaceType)
        {
            if (effectInterfaceType == null || EffectsManager.FindOptions(effectInterfaceType)?.LoopsSeverity == true)
            {
                return;
            }

            if (!Loops.Remove(effectInterfaceType) || !Icons.TryGetValue(effectInterfaceType, out List<EffectIcon> icons))
            {
                return;
            }

            foreach (EffectIcon icon in icons)
            {
                EffectSeverityPulse.Stop(icon);
            }
        }

        /// <summary>Plays the loop on a fresh icon. Returns false when the effect does not loop.</summary>
        internal static bool TryPlayLoop(Type interfaceType, EffectIcon icon)
        {
            if (!IsLooping(interfaceType))
            {
                return false;
            }

            if (!Loops.TryGetValue(interfaceType, out LoopState loop))
            {
                loop = new LoopState
                {
                    Slide = EffectsManager.FindOptions(interfaceType).SeveritySlide,
                    StartTime = Time.unscaledTime
                };

                Loops[interfaceType] = loop;
            }

            Announced.Add(interfaceType);
            EffectSeverityPulse.PlayLoop(icon, loop.Slide, loop.StartTime);

            return true;
        }

        //Plays a single animation and remembers it for <see cref="TryResume"/>
        internal static void PlayOnce(Type interfaceType, EffectIcon icon, EffectSeverity severity, bool slide)
        {
            float startTime = Time.unscaledTime;

            Playing[interfaceType] = new PlayingAnnouncement
            {
                Severity = severity,
                Slide = slide,
                StartTime = startTime
            };

            EffectSeverityPulse.Play(icon, severity, slide, startTime);
        }

        // Continue the animation the old icon was playing
        internal static bool TryResume(Type interfaceType, EffectIcon icon)
        {
            if (!Playing.TryGetValue(interfaceType, out PlayingAnnouncement playing))
            {
                return false;
            }

            if (Time.unscaledTime - playing.StartTime >= EffectSeverityPulse.DurationOf(playing.Severity))
            {
                Playing.Remove(interfaceType);
                return false;
            }

            EffectSeverityPulse.Play(icon, playing.Severity, playing.Slide, playing.StartTime);
            return true;
        }

        private static bool IsLooping(Type interfaceType)
        {
            return Loops.ContainsKey(interfaceType) || EffectsManager.FindOptions(interfaceType)?.LoopsSeverity == true;
        }

        private static bool IsOnAnotherBodyPart(IHealthEffect removed)
        {
            Player player = EffectsManager.RaidPlayer;
            if (player?.HealthController == null)
            {
                return false;
            }

            foreach (IHealthEffect effect in player.HealthController.GetAllEffects())
            {
                if (effect != null && !Il2CppTypeBridge.SameInstance(effect, removed)
                    && Il2CppTypeBridge.SameType(effect.Type, removed.Type) && effect.Active)
                {
                    return true;
                }
            }

            return false;
        }

        internal static void NotifyAdded(IHealthEffect effect)
        {
            if (effect != null)
            {
                Type type = Il2CppTypeBridge.ToManaged(effect.Type);

                // A new effect (including a refreshed/re-added one) can be announced again
                Announced.Remove(type);
                Playing.Remove(type);
            }
        }

        internal static void NotifyRemoved(IHealthEffect effect)
        {
            if (effect != null)
            {
                Type type = Il2CppTypeBridge.ToManaged(effect.Type);

                Announced.Remove(type);
                Pending.Remove(type);
                Playing.Remove(type);

                if (!IsOnAnotherBodyPart(effect))
                {
                    Loops.Remove(type);
                }
            }
        }

        internal static void MarkExisting(IEnumerable<IHealthEffect> effects)
        {
            if (effects == null)
            {
                return;
            }

            foreach (IHealthEffect effect in effects)
            {
                if (effect != null)
                {
                    Announced.Add(Il2CppTypeBridge.ToManaged(effect.Type));
                }
            }
        }

        internal static void Reset()
        {
            Announced.Clear();
            Icons.Clear();
            IconTypes.Clear();
            Pending.Clear();
            Playing.Clear();
            Loops.Clear();
            _panel = null;
        }

        internal static void RememberPanel(CharacterHealthPanel panel)
        {
            _panel = panel;
        }

        /// <summary>
        /// Pull the HUD panel up
        /// </summary>
        internal static void ShowPanel(CharacterHealthPanel panel, EffectSeverity severity)
        {
            if (panel == null)
            {
                return;
            }

            if (severity == EffectSeverity.Critical)
            {
                if (panel.AutoHide)
                {
                    panel.AnimatedShow(false);
                }
            }
            else if (panel.AutoHide && !panel.AnyCriticalEffects)
            {
                panel.AnimatedShow(true);
            }
        }

        /// <summary>
        /// True the first time this marker interface is shown since it was added
        /// </summary>
        internal static bool ShouldAnnounce(Type interfaceType)
        {
            return interfaceType != null && Announced.Add(interfaceType);
        }

        internal static void RegisterIcon(Type interfaceType, EffectIcon icon)
        {
            if (interfaceType == null || icon == null)
            {
                return;
            }

            if (IconTypes.TryGetValue(icon, out Type oldType))
            {
                if (oldType == interfaceType)
                {
                    return;
                }

                RemoveIcon(oldType, icon);
            }

            IconTypes[icon] = interfaceType;

            if (!Icons.TryGetValue(interfaceType, out List<EffectIcon> icons))
            {
                icons = new List<EffectIcon>(1);
                Icons[interfaceType] = icons;
            }

            if (!icons.Contains(icon))
            {
                icons.Add(icon);
            }
        }

        internal static void UnregisterIcon(EffectIcon icon)
        {
            if (icon == null)
            {
                return;
            }

            if (IconTypes.TryGetValue(icon, out Type interfaceType))
            {
                IconTypes.Remove(icon);
                RemoveIcon(interfaceType, icon);
            }
        }

        internal static bool TryTakePending(Type interfaceType, out EffectSeverity severity, out bool slide)
        {
            severity = EffectSeverity.None;
            slide = true;

            if (interfaceType == null || !Pending.TryGetValue(interfaceType, out PendingAnnouncement pending))
            {
                return false;
            }

            Pending.Remove(interfaceType);
            Announced.Add(interfaceType);
            severity = pending.Severity;
            slide = pending.Slide;
            return true;
        }

        internal static bool HasActiveCritical()
        {
            Player player = EffectsManager.RaidPlayer;
            if (player?.HealthController == null)
            {
                return false;
            }

            foreach (IHealthEffect effect in player.HealthController.GetAllEffects())
            {
                if (effect == null || !effect.Active)
                {
                    continue;
                }

                Type type = Il2CppTypeBridge.ToManaged(effect.Type);
                EffectOptions options = EffectsManager.FindOptions(type);
                if (options?.Severity == EffectSeverity.Critical || Loops.ContainsKey(type))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryPlay(Type interfaceType, EffectSeverity severity, bool slide)
        {
            if (!Icons.TryGetValue(interfaceType, out List<EffectIcon> icons) || icons.Count == 0)
            {
                return false;
            }

            bool played = false;
            for (int i = icons.Count - 1; i >= 0; i--)
            {
                EffectIcon icon = icons[i];
                if (icon == null)
                {
                    icons.RemoveAt(i);
                    continue;
                }

                PlayOnce(interfaceType, icon, severity, slide);
                played = true;
            }

            if (icons.Count == 0)
            {
                Icons.Remove(interfaceType);
            }

            return played;
        }

        private static void RemoveIcon(Type interfaceType, EffectIcon icon)
        {
            if (!Icons.TryGetValue(interfaceType, out List<EffectIcon> icons))
            {
                return;
            }

            icons.RemoveAll(candidate => candidate == null || ReferenceEquals(candidate, icon));

            if (icons.Count == 0)
            {
                Icons.Remove(interfaceType);
            }
        }
    }
}
