Tabs {.tabset}
==============

Overview
------------

![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/alert_red.png?raw=true)
**This is an API for modders, it doesn't add anything to the game by itself.**
![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/alert_red.png?raw=true)

A library that takes care of all the **plumbing** required to add **custom health effects** to SPT mods, making it as easy as it possibly can be. For free.

### Offers
- Creating and managing custom health effects with custom descriptions and icons.
- Creating custom buffs within the effect (i.e Strength +10).
- Creating stimulator-like health effects.
- Managing health and limbs with many helpers.
- Creating, managing and driving custom screen effects with ease. Currently ships FastVignette, Edge Screen Blur, and Fullscreen Blur.
- Independence of other mods using same API calls - library is idempotent, so certain calls would be ignored, or stack on each other. (For example if you have two mods that add blur and vignettes, they will stack on top)
- And so much more.

Navigate to **API Docs** to see how to work with it and make your own logic.

> Please note that some functions inside may not be final and are subject to change. I suggest reading through API Docs carefully to get a precise understanding of what this API does.

Setting Up
------------
You have to reference this API in your project by downloading the release and extracting .dll (or the project off GitHub) file whenever you like.

Then reference it inside your .csproj file.

![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) [**Recommended**] Example (With Project):
```xml
<ItemGroup>
   <ProjectReference Include="..\EFTEffectManager\EFTEffectManager.csproj" />
</ItemGroup>
```


![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_small.png?raw=true) Example (With .dll):
``` xml
<Reference Include="EFTEffectManager">
   <HintPath>..\..\dev\ModFolder\EFTEffectManager.dll</HintPath>
</Reference>
```

The mod and the project are well documented and will also provide you useful tooltips inside your IDE.


API Docs and Examples
------------
### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/notification_icon_note.png?raw=true) Generic Calls
- `EffectsManager.Init()` - Installs all Harmony patches (idempotent). Should be called at the start before doing anything else inside your mod.
- `EffectsManager.RegisterEffect<T>(EffectOptions options = null)` - Registers one effect class and its lifecycle in every EFT registry.  
  Constraint: `T : ActiveHealthController.Effect, new()`.  
  Returns an `EffectRegistration`.
- `EffectsManager.RegisterEffect<T>(Assembly pluginAssembly, EffectOptions options = null)` - Same as above, but tells the API which assembly hosts your `IconFilePath` (pass `typeof(Plugin).Assembly`). This is the recommended to use if your mod is located in another folder inside Plugins dir.
- `EffectsManager.RegisterEffectsFrom(Assembly, Func<Type, EffectOptions> optionsFactory = null)` - Registers every concrete effect type in an assembly (the scanned assembly is used as the icon host).
  `EffectsManager.MovementSpeedPenalties` - Registry of movement speed penalty providers (if there is any other mods providing movement speed penalties)
- `EffectsManager.ErgonomicsPenalties` - Registry of ergonomics penalty providers (if there is any other mods providing ergonomics penalties).
- `EffectsManager.IsLocalPlayer(Player)` - Helper. Does a bit more checks rather than just `IsYourPlayer` and backed by a `PlayerHealthController`.
- `EffectsManager.IsLocalController(IHealthController)` - True for the local player's health controller.
- `EffectsManager.RefreshPenalties(Player)` - Re-runs recalculations for a player that Effects Manager supports - `ErgonomicsPenalties` and `MovementSpeedPenalties` (done automatically, and is added just in case).

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/notification_icon_note.png?raw=true) Helpers

Little wrappers around the vanilla health controller.
Everything is null-safe, and turns exceptions into API log entries.

- `EffectsManager.RollChance(int chance)` - Percentage roll: 0 = never, 100 = always.
- `EffectsManager.MakeCharacterSpeak(int chance = 100, EPhraseTrigger phrase)` - rolls the chance, then plays whatever phrase you choose. Targets you.
- `EffectsManager.MakeCharacterSpeak(Player player, int chance = 100, EPhraseTrigger phrase)` - same, for an explicit player (bots included).
- `EffectsManager.SayPhrase(EPhraseTrigger phrase, int chance = 100, float delay = 0f, Player player = null)` - full saying pipeline for any voice line. (Recommended)

Returns `true` only when the roll passed **and** the voice bank actually had something to play.

Worth using (if you are lazy to look them all up): `OnBeingHurt`, `HurtLight`, `HurtMedium`, `HurtHeavy`, `HurtNearDeath`, `Bleeding`, `LegBroken`, `HandBroken`, `OnAgony`.

**Queries** - work on any `IHealthController`.

- `EffectsManager.FindEffect<T>(controller, bodyPart)` - Started instance of `T`, or null.
- `EffectsManager.HasEffect<T>(controller, bodyPart)` - true for Added **or** Started, so delayed effects count too.
- `EffectsManager.IsBleeding(controller, bodyPart)` / `IsFractured(...)` / `HasPain(...)` / `HasPainKiller(...)` - they speak for themselves, built on marker interfaces (`IBleeding`, `IFracture`, `IPain`, `IPainKiller`).
- `EffectsManager.HasStimulatorBuff(controller, buffType)` - active stim buff of that `EStimulatorBuffType`.
- `EffectsManager.GetHealthFraction(controller, bodyPart)` / `GetEnergyFraction(controller)` / `GetHydrationFraction(controller)` - normalized `0..1`.
- `EffectsManager.IsPartDestroyed(controller, bodyPart)` - blacked-out check.

**Actions** - any **alive** `ActiveHealthController` (local player or bots), each returns whether the change really happened
Most of the actions are run through EFTs pipeline.

- `EffectsManager.HealPart(controller, bodyPart, amount)` - plain HP restore through, skips destroyed / already full limbs.
- `EffectsManager.DamagePart(controller, bodyPart, amount, damageType = EDamageType.Undefined)` - pain roll, bleed/fracture rolls, over damage spread, limb destruction, death. Use `HealPart`-style direct changes when you don't want any of that.
- `EffectsManager.RestoreBodyPart(controller, bodyPart, healthPenalty = 0.5f)` - surgery style: only works on a blacked-out limb, head/chest excluded, keeps HP penalty.
- `EffectsManager.FullRestoreBodyPart(controller, bodyPart)` - blacked-out part back at full HP with its bleeds cleared (head/chest included).
- `EffectsManager.RestoreFullHealth(controller)` - every part healed in one call.
- `EffectsManager.GivePainKiller(controller)` - the painkiller effect. (wow)
- `EffectsManager.ApplyPain(controller, bodyPart, duration = null, residueTime = null, strength = null)` - native Pain effect; hidden by painkillers.
- `EffectsManager.ApplyBleed(controller, bodyPart, heavy = false)` / `EffectsManager.ApplyFracture(controller, bodyPart)` - forced variant, no immunity / blocker rolls.
- `EffectsManager.ClearBleeds(controller, bodyPart)` - remove every bleed.
- `EffectsManager.ClearNegativeEffects(controller, bodyPart)` - "cure everything" - remove every non-permanent and negative effect (fractures, pain, bleeds, your custom effects).

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Examples:
```csharp
// left leg got shot: 40% grunt, then it starts bleeding
EffectsManager.MakeCharacterSpeak(40);
EffectsManager.ApplyBleed(myPlayer.HealthController, EBodyPart.LeftLeg);

// patch the player up without touching anything else
EffectsManager.HealPart(myPlayer.HealthController, EBodyPart.Stomach, 15f);

// 40% of the calls - the vanilla "ugh"
EffectsManager.MakeCharacterSpeak(40);

EffectsManager.MakeCharacterSpeak(100, EPhraseTrigger.LegBroken);
EffectsManager.MakeCharacterSpeak(25,  EPhraseTrigger.HurtNearDeath);

// Generic call with a delay
EffectsManager.SayPhrase(EPhraseTrigger.NeedHelp, chance: 25, delay: 1.5f);

// Perform checks 
IHealthController hc = myPlayer.HealthController;

float hp = EffectsManager.GetHealthFraction(hc);   // whole body, 0..1
bool isHurt = hp < 0.4f && EffectsManager.HasPain(hc);
bool isLegBleeding = EffectsManager.IsBleeding(hc, EBodyPart.LeftLeg);
```

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) **Vignettes** - independent full-screen overlays

Draw simple vignettes with one line of code. Or more, if you want

- `FastVignette.Play(FastVignetteOptions options = null)` - create one vignette and get a return of `FastVignetteHandle` (see below).
- `FastVignette.Play(strength, duration, fadeIn = 0.25f, fadeOut = 0.5f, color = null, range = 0.85f, sortingOrder = -100)` - one-shot vignette. Play it whenever you want once, and forget.
- `FastVignette.Create(FastVignetteOptions options = null)` - creates a vignette with unlimited lifetime; to make it work, use the returned handle.
- `FastVignette.Clear()` - immediately removes every vignette created through the API. The end of a raid does this automatically.

**FastVignetteOptions**:

- `Color` - color (surprise) of a vignette.
- `Strength` - peak opacity, 0..1.
- `Range` - how far the vignette reaches toward the center, 0..1.
- `Duration` - time in seconds, fades included. 0 or float.PositiveInfinity keeps it alive until you stop it.
- `FadeIn` / `FadeOut` - seconds to go from invisible to `Strength` and back.
- `SortingOrder` - canvas order. -100 keeps it below the HUD and stacking with other FastVignettes.
- `UnscaledTime` - `true` (default) keeps animating in pause. Set it to `false` when the animation should follow `Time.timeScale`. Usually more of a compat with Pause mods.

**FastVignetteHandle**:

- `IsAlive`, `Strength`, `Alpha`, `Color`, `Range` - live states of the handle
- `SetStrength(float)` - fades toward the new strength (0..1). Call it every frame for smooth transition
- `FadeOut(seconds = -1f)` - fades out using `FadeOut` (or the override) and then removes itself.
- `Stop()` - removes the vignette (no fade out).

```csharp
// Play once
FastVignette.Play(strength: 0.8f, duration: 1.2f, fadeIn: 0.1f, fadeOut: 0.6f);

// Vignette driven by your own logic
FastVignetteHandle vignette = FastVignette.Create(new FastVignetteOptions
{
    Color = new Color(0.15f, 0f, 0f),
    Range = 0.9f,
    FadeIn = 0.2f,
    FadeOut = 0.8f,
});

// ...each tick, somewhere in the mod
vignette.SetStrength(someValueHere);   // 0..1

// ...when done
vignette.FadeOut();
```

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) **Blurs** - blurred edges or the whole screen

Simple as is. Blur whatever, whenever, however you want.

- `BlurEdges` - blurs the edges.
- `BlurScreen` - blurs the entire screen.

Both have:

- `Play(BlurOptions options = null)` - creates one blur and returns a `BlurHandle`.
- `Play(strength, duration, fadeIn = 0.25f, fadeOut = 0.5f, blurSize = 0.5f)` - shorthand for a one-shot blur. `BlurEdges` also takes `range = 0.85f` at the end.
- `Create(BlurOptions options = null)` - creates a blur with unlimited lifetime; drive it through the returned handle.
- `Clear()` - immediately removes every blur. Use at risk.

`BlurOptions`:

- `Strength` - peak opacity, 0..1.
- `Range` - how far the blur reaches toward the center, 0..1. BlurEdges only.
- `BlurSize` - blur radius, 0..1. 0 is a light blur, 1 is a strong blur.
- `Duration`, `FadeIn`, `FadeOut` - lifetime and fades, same meaning as `FastVignetteOptions`.
- `Color` - tint multiplied into the blurred image. White (default) keeps the original colors; a dark tint darkens the blurred area.
- `UnscaledTime` - fade timing, default `true`.

`BlurHandle` also mirrors `FastVignetteHandle`.

```csharp
// Blur the edges for a moment
BlurEdges.Play(strength: 0.9f, duration: 1.5f, fadeIn: 0.1f, fadeOut: 0.5f, blurSize: 0.6f);

// Blur everything for a moment
BlurScreen.Play(strength: 1f, duration: 1f);

// Blur driven by your own values
BlurHandle blur = BlurEdges.Create(new BlurOptions
{
    BlurSize = 0.5f,
    Range = 0.9f,
});

// ...each tick
blur.SetStrength(amount);   // 0..1

// ...when done
blur.FadeOut();
```

> Blur is real screen (GPU) work. It is relatively cheap, but be careful and use blurs only while the effect is actually needed.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) **HUD severity** - announce an effect on the in-raid health panel

Set these in `EffectOptions`:

- `Severity` - `None` (default), `Mild` (yellow beam) or `Critical` (red beam, the icon jumps, and the health panel stays visible).
- `SeveritySlide` - `false` turns off the icon jump for `Critical`.
- `SeverityLoop` - `true` repeats the `Critical` animation for as long as the effect is active.

To trigger it yourself, use `EffectSeverityHud.Announce(effect, severity, slide = true)` for a single play, or `EffectSeverityHud.StartLoop(effect, slide = true)` and `EffectSeverityHud.StopLoop(effect)` when an effect turns critical halfway through.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) **Skills** - temporary skill levels, just like how stims give you skill buffs.

- `EffectsManager.AddSkillBonus(controller, skill, points)` - `AddSkillBonus(hc, ESkillId.Strength, 5)` = "Strength +5" until it is taken back. Negative `points` = a temporary debuff. Stacks with stims and any other bonus.
- `EffectsManager.RemoveSkillBonus(controller, skill, points)` - pass the same points you passed to `AddSkillBonus`. Never takes back more than this API added, so a stimulator's own bonus (or another effect's) always survives.
- `EffectsManager.GetSkillBonus(controller, skill)` - skill levels this API added right now (0 = none of ours).
- `EffectsManager.GetSkillSummaryLevel(controller, skill)` - the effective level the game counts: level + every active bonus, stims included.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example
```csharp
IHealthController hc = myPlayer.HealthController;

EffectsManager.AddSkillBonus(hc, ESkillId.Strength, 5);   // Strength +5
int shown = EffectsManager.GetSkillSummaryLevel(hc, ESkillId.Strength);

EffectsManager.RemoveSkillBonus(hc, ESkillId.Strength, 5); // take it back
```

Effects normally should not call these manually - declare `EffectOptions.SkillBuffs` instead and the API adds/removes the bonus with the effect's Started / residue / removal lifecycle for you.

**Stims** - Find out what injector went in

- `EffectsManager.GetStimBuffSettings(buffsName)` - buff settings a stim of that kind carries (`BuffType`, `Value`, `Duration`, `SkillName`), or null when the key is unknown.
- `EffectsManager.GetStimBuffTypes(buffsName)` - just the `EStimulatorBuffType` list.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example
```csharp
EffectsManager.StimApplied += (controller, usage) =>
{
    // If you don't know how to find a templateId, go this way
    Plugin.Log.LogInfo($"[MyMod] stim {usage.BuffsName} ({usage.TemplateId})");

    // "any stim that heals over time"
    if (usage.HasBuff(EStimulatorBuffType.HealthRate))
        EffectsManager.MakeCharacterSpeak(25, EPhraseTrigger.OnBeingHurt);

    // "I want exactly THAT injector", matched by template id
    if (usage.TemplateId == AdrenalineTemplateId)
        EffectsManager.AddSkillBonus(controller, ESkillId.Strength, 5);
};
```

**Physical & stamina** - `player.Physical` without the plumbing (any player, bots included)

- `EffectsManager.GetStamina(player)` / `GetMaxStamina(player)` / `GetStaminaFraction(player)` - the sprint pool, normalized version included.
- `EffectsManager.AddStamina(player, amount)` - moves the pool, clamped between 0 and the max (negative drains it). True when it actually changed.
- `EffectsManager.IsExhausted(player)` - the vanilla "out of breath" threshold.
- `EffectsManager.GetStaminaRestoreRate(player)` - how fast the stamina comes back.
- `EffectsManager.SetStaminaRestoreRate(player, rate)` / `AddStaminaRestoreRate(player, delta)` - both return the **previous** rate, so a boost is one line to take back again.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example
```csharp
Player player = EffectsManager.RaidPlayer;

// boost the regen and keep the old rate it replaced
float oldRate = EffectsManager.AddStaminaRestoreRate(player, 2f);
EffectsManager.AddStamina(player, 50f);   // +50, clamped to the max

// ...later - your own timer, or the effect's Residue()/Removed():
EffectsManager.SetStaminaRestoreRate(player, oldRate);
```

![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_small.png?raw=true) Queries accept any controller (bots included). The action helpers do too, but remember that **Effects Manager events only fire for the local player** - so chains built on `LocalEffect`, `MedCuredEffect` and friends stay raid-player only.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/notification_icon_note.png?raw=true) Events You can Subscribe to

```csharp

// Works like strength update notification - useful in some cases.
EffectsManager.LocalEffectUpdated     += (player, IHealthEffect) => { };

// Fires when a chosen effect has been added, including delayed ones.
EffectsManager.LocalEffectAdded       += (player, IHealthEffect) => { };

// Fires when a chosen effect has started.
EffectsManager.LocalEffectStarted     += (player, IHealthEffect) => { };

// Native removal. ForceRemove can also produce residue first.
EffectsManager.LocalEffectRemoved     += (player, IHealthEffect) => { };

// Fires when a chosen effect has residued.
EffectsManager.LocalEffectResidued    += (player, IHealthEffect) => { };

// Fires when a chosen body part was destroyed.
// Also includes optional damageType.
EffectsManager.LocalBodyPartDestroyed += (player, bodyPart, damageType) => { };

// This Event fires per cured effect (fracture, bleed, etc) after `MedHealTriggers` ran
// A handler can already observe newly created effects.
// Events run before the penalty refresh for registered effects.
// Includes vanilla EFT effects!
EffectsManager.MedCuredEffect         += (controller, effect) => { };

// Stim cure only.
EffectsManager.StimCuredEffect        += (ActiveHealthController, IHealthEffect) => { };

// Accepted stim creates or refreshes a native effect.
EffectsManager.StimDebuffedEffect     += (player, bodyPart, damageType) => { };

// Accepted native activation/deactivation
EffectsManager.StimBuffChanged        += (player, bodyPart, damageType) => { };

// A stimulator went in - once per usage, stacking included.
// Tells you WHICH stim
EffectsManager.StimApplied            += (controller, usage) => { };

// The raid player took damage - from any source.
EffectsManager.OnHit                  += (hit) => { };

// A bullet flew nearby us (the one that triggers our PMC/SCAV being angry)
EffectsManager.OnBulletWhizz          += (whizz) => { };

```

`StimApplied` fires **before** the stim's chance / immunity rolls, so the buffs it lists may still not activate - `StimBuffChanged` tells you what was accepted.

One-shot stim entries can be accepted with `buff.Active == false`. Observe StimBuffChanged for these.

Set `EffectsManager.DiagnosticsEnabled = true` for API trace logs.

For more, please see  **"Custom Logic Example"** tab.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/notification_icon_note.png?raw=true)EffectOptions

These options are used to register your effect.

- `DisplayName` - Optional display text for the health tooltip. Leave it empty to use EFT�s localized effect name. Color tags are supported.
- `NameColor` - Optional `Color` for the effect name. The timer suffix keeps its normal color.
- `Description` - Static line(s) shown under the effect name in the health UI tooltip. Use `\n` for multiple lines. Raw text - call `.Localized()` yourself if you need localization. Color tags are supported here too.
- `DescriptionProvider` - `Func<IHealthEffect, string>` for dynamic lines. Called every time the tooltip refreshes (about once per second while hovered, plus on effect add/update/residue/remove), so it can show live values. Return `null`/empty to fall back to `Description`.
- `DescriptionColor` - Optional `Color` applied to the whole description. Rich-text tags inside the description still override it.
- `IconFilePath` - Path to the PNG icon - relative paths resolve next to the assembly hosting the icon (the plugin you passed to `RegisterEffect<T>(Assembly, ...)`, `IconAssembly`, or the effect type's own assembly). With a missing/broken image the effect stays hidden in the health UI and you'll get notified about it.
- `IconAssembly` - Assembly that hosts `IconFilePath`. Usually `typeof(Plugin).Assembly`.
- `IconSprite` - Existing sprite, takes priority over the file icon (`IconFilePath`).
- `InvalidatedBy` - Removes the custom effect when a matching effect starts on the same part. Matches classes and marker interfaces. (For example `typeof(IFracture)` would invalidate whatever custom effect you've had on a limb).
- `MedHealTriggers` - Effect types whose cure creates this effect on the same body part. Fed by **meds and stimulators** alike (a stim that force-residues a fracture counts exactly like a medkit).
- `StimHealTriggers` - Same idea, but only fires when the cure came from a stimulator - for mods that want to treat stims differently from medkits.
- `StimDebuffTriggers` - Effect types that, when a stimulator *adds/refreshes* them (Fracture, HeavyBleeding, Pain, ...), create this effect on the same body part. Nothing fires when the stim's chance roll fails or immunity absorbs it.
- `StimBuffTriggers` - `EStimulatorBuffType`s that, when a stimulator buffs with them, create this effect on `EBodyPart.Head` (the effect is still going to be global).
- `SkillBuffs` - Temporary skill levels while the effect is **Started**. Writes into the very same `Skill.Buff` pool stimulators use (so it stacks with them), takes it back when the effect leaves the Started state (residue, removal, raid end). Negative values take levels away.
- `EffectKind` - `0` = regen, `1` = health loss. Set it together with the three rates below and the toolkit both APPLIES them every frame (real `ChangeHealth` / `ChangeEnergy` / `ChangeHydration`, one random body part per tick for health - 1:1 EFT replica) and advertises them through the EFT's `SetHealthRatesPerSecond` plumbing so the health UI shows them.
- `HealthRegenPerSecond` - Health per second. Positive = healing in REGEN mode; the sign flips in DEGRADATION mode (positive then means damage/sec). Body-wide (random part per tick), not limb specific.
- `EnergyDrainPerSecond` / `HydrationDrainPerSecond`(0) - Drains per second: positive = draining in **both** modes, negative = a gain.
- `Strength` - Effect strength passed to `AddEffect` (EFT's default `1`). Rate effects scale their pushed rates by it.
- `DelayTime` / `WorkTime` / `ResidueTime` - Lifetime overrides passed to `AddEffect`. `null` means "use the effect class' `Default*` values".
- `RemoveOnBodyPartDestroyed` - Cleanup when the limb is destroyed.
- `PersistAcrossRaids` - Only works if the effect implements `IRestorable` (warning will be logged otherwise).
- `OfflineEffectType` - `OfflineHealthController.Effect` counterpart - same class name and marker interface as the active effect. Required (together with `IRestorable`) for `PersistAcrossRaids = true`.
- `NetworkEffectType` - `NetworkHealthController.Effect` counterpart - same class name and marker interface as the active effect. **Required for Fika**, see the "Fika" section above.

Every property in **EffectOptions** is optional because the default to either null, 0, or an empty list.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example
```csharp

// "Strength +5" for as long as the effect is Started, taken back automatically
// This is a preferred of doing it - call
var options = new EffectOptions
{
    DisplayName = "Adrenalin Surge",
    // Taken from mod directory!
    IconFilePath = "Icon.png",
    SkillBuffs = { [ESkillId.Strength] = 5 },
};

EffectsManager.RegisterEffect<AdrenalSurge>(typeof(Plugin).Assembly, options);
```

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example - Descriptions and colors

Everything below is TextMeshPro text, so you can color the whole line, color parts of it, or change colors live.

**Effects/AdrenalSurge.cs** - the effect (with one custom field for the example):

```csharp
using EFT.HealthSystem;

public interface IAdrenalSurge : IHealthEffect { }

public sealed class AdrenalSurge : ActiveHealthController.Effect, IAdrenalSurge, IEffectTriggersUIPanel
{
    public override float DefaultDelayTime   => 0f;
    public override float DefaultWorkTime    => 60f;
    public override float DefaultResidueTime => 0f;

    // Something that the description provider can read
    public float BonusStrength => 5f;
}
```

**Plugin.cs**

```csharp
using EFT.HealthSystem;
using EFTEffectManager;
using UnityEngine;

EffectRegistration surge = EffectsManager.RegisterEffect<AdrenalSurge>(
    typeof(Plugin).Assembly,
    new EffectOptions
    {
        // "Surge" gets its own color, the rest is tinted by NameColor
        DisplayName = "Adrenalin <color=#FFD166>Surge</color>",
        NameColor = new Color(1f, 0.45f, 0.35f),

        IconFilePath = "AdrenalinSurge.png",

        // Shown when the provider is missing / returns empty
        Description = "Strength +5\nStamina recovery boosted",
        DescriptionColor = new Color(0.7f, 0.85f, 1f),

        // Dynamic description. Overrides Description while it returns text
        // Called once per second while the tooltip is open
        DescriptionProvider = effect =>
        {
            float bonus = effect is AdrenalSurge adrenal ? adrenal.BonusStrength : 5f;
            int seconds = Mathf.Max(0, Mathf.RoundToInt(effect.TimeLeft));

            // Color tags override DescriptionColor for this part
            string timer = seconds < 10
                ? $"<color=#FF5555>{seconds}s left</color>"
                : $"<color=#88FF88>{seconds}s left</color>";

            return $"<b>Strength +{bonus:0}</b>\n{timer}";
        },
    });
```

### Coloring the whole text vs. parts of it

`NameColor` / `DescriptionColor` are convenience wrappers that put one `<color=...>` around the whole string. Inline tags are normal TextMeshPro tags and win for the segment they wrap.

**Whole name colored** (timer stays normal):

```csharp
DisplayName = "Adrenalin Surge",
NameColor = new Color(1f, 0.45f, 0.35f),
```

**Part of the name colored:**

```csharp
DisplayName = "Adrenalin <color=#FFD166>Surge</color>",
// no NameColor needed
```

**Whole description colored:**

```csharp
Description = "Strength +5\nStamina recovery boosted",
DescriptionColor = new Color(0.7f, 0.85f, 1f),
```

**Part of the description colored:**

```csharp
Description =
    "<b>Strength +5</b>\n" +
    "<color=#88FF88>Stamina recovery boosted</color>",
// DescriptionColor is optional - the inline tags will still override it
```

**Mixed formatting, multiple lines and sizes:**

```csharp
Description =
    "<size=110%><b>Adrenalin Surge</b></size>\n" +
    "Strength <color=#FFD166>+5</color>\n" +
    "<i><color=#AAAAAA>Stamina recovery boosted</color></i>";
```

**Dynamic color based on the effect's state:**

```csharp
DescriptionProvider = effect =>
{
    float left = effect.TimeLeft;
    string color = left < 10f ? "#FF5555" : "#88FF88";

    return $"<color={color}>{left:0}s left</color>";
},
```

**Fallback to the static description:**

```csharp
Description = "Fallback line",
DescriptionProvider = effect => effect.TimeLeft < 10f ? "Almost gone" : null,
```

Returning `null` or an empty string falls back to `Description`.

### Description/color notes

- Supported TextMeshPro tags include `<color=#RRGGBB>`, `<color=#RRGGBBAA>`, named colors (`<color=red>`), `<b>`, `<i>`, `<size=...>` and `\n` for new lines.
- `NameColor` does **not** color the timer suffix (`(42)` for example), only the name.
- `DescriptionColor` wraps the whole description, including provider output. Color tags inside still override it per tag.
- `Description` is raw text - call `.Localized()` yourself if you need localization. An explicit `DisplayName` is also used verbatim. Close inline tags so formatting ends before the timer and subsequent lines.
- `DescriptionProvider` receives the live `IHealthEffect`. Cast it to your effect class only when you need your own fields. Use a safe pattern like `effect is AdrenalSurge adrenal ? adrenal.BonusStrength : 5f`.
- The tooltip reads `DisplayName` and `NameColor` on each refresh. Setting `NameColor` alone tints the localized name.
- An existing description row reads `Description`, `DescriptionProvider`, and `DescriptionColor` on each refresh and survives buff-list replacement. If both description fields were empty when EFT constructed the effect description, assigning one later takes effect when EFT constructs a new description.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/notification_icon_note.png?raw=true) Rate effects (regen / health loss)

**Q: How it works?**  
A: Exactly like EFT's rate effects (Health Rate stims, Dehydration): API ticks `ChangeHealth` / `ChangeEnergy` / `ChangeHydration` calls every frame while the effect is **Started**, and also advertises the rates through the EFT's `SetHealthRatesPerSecond` so the effect shows in the health UI like a stim buff.

- Health lands on **one random body part per tick** and skips full / destroyed parts - the same pattern EFT's HealthRate buffs use. Rate effects are therefore body-wide, not limb specific.
- Energy / hydration are global.
- Everything is multiplied by the effect's Strength param.
- Sign rules: `HealthRegenPerSecond` positive = healing in REGEN (0) mode and damage/sec in DEGRADATION (1) mode, energy/hydration positive = drain in **both** modes (negative = a gain).

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example - Regeneration

**Effects/Regeneration.cs** - The effect:

```csharp
using EFT.HealthSystem;

public interface IRegeneration : IHealthEffect { }

public class Regeneration : ActiveHealthController.Effect, IRegeneration, IEffectTriggersUIPanel
{
    public override float DefaultDelayTime   => 0f;
    public override float DefaultWorkTime    => 300f;   // 5 minutes
    public override float DefaultResidueTime => 0f;
}
```

**Plugin.cs** - Registration (icon + rates in one place):

```csharp
EffectRegistration regeneration = EffectsManager.RegisterEffect<Regeneration>(
    typeof(Plugin).Assembly, new EffectOptions
{
    DisplayName             = "Regeneration",
    IconFilePath            = "Regeneration.png",   // next to YOUR plugin dll or + folder
    EffectKind              = 0,                     // regen
    HealthRegenPerSecond    = 0.4f,                  // +0.4 hp/s
    EnergyDrainPerSecond    = 0.15f,                 // the healing costs energy
    HydrationDrainPerSecond = 0.1f,
    PersistAcrossRaids      = false,                 // recovery belongs to this raid
});

// ...and grant it from your own logic
regeneration.Add(myPlayer.HealthController, EBodyPart.Head);
```

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example - Health Loss

**Effects/RadSickness.cs**:

```csharp
using EFT.HealthSystem;

public interface IRadSickness : IHealthEffect { }

public class RadSickness : ActiveHealthController.Effect, IRadSickness, IEffectTriggersUIPanel
{
    public override float DefaultWorkTime => 120f; // 2 minutes
}
```

**Plugin.cs**:

```csharp
EffectsManager.RegisterEffect<RadSickness>(typeof(Plugin).Assembly, new EffectOptions
{
    DisplayName              = "Radiation sickness",
    IconFilePath             = "RadSickness.png",
    EffectKind               = 1,         // degradation - health sign flips so we lose health
    HealthRegenPerSecond     = 0.3f,      // -> 0.3 hp/s of DAMAGE to a random limb
    EnergyDrainPerSecond     = 0.2f,      // drains stay drains in both modes
    HydrationDrainPerSecond  = 0.2f,
    PersistAcrossRaids       = false,
});
```

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example - Stim Buff Trigger + Rates altogether

Effects can be **UI + rates + triggers at once**.  
Let's see how we would add for example "Adrenaline crash" that the API would create when a stimulator buffs with `StaminaRate`, show our own icon, drains hydration while it lasts and disappears when painkiller effect starts. Should be easy?

**Effects/AdrenalineCrash.cs**:

```csharp
using EFT.HealthSystem;

public interface IAdrenalineCrash : IHealthEffect { }

public class AdrenalineCrash : ActiveHealthController.Effect, IAdrenalineCrash, IEffectTriggersUIPanel
{
    // We don't need anything else here
    public override float DefaultWorkTime => 60f;
}
```

**Plugin.cs**:

```csharp
EffectsManager.RegisterEffect<AdrenalineCrash>(typeof(Plugin).Assembly, new EffectOptions
{
    DisplayName             = "Adrenaline crash",
    IconFilePath            = "AdrenalineCrash.png",
    StimBuffTriggers        = { EStimulatorBuffType.StaminaRate },  // stim buffed -> create on Common
    InvalidatedBy           = { typeof(IPainKiller) },             // painkiller starts -> custom effect is gone
    EffectKind              = 1,
    HydrationDrainPerSecond = 0.5f,
    PersistAcrossRaids      = false,
});
```

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example - Med Trigger + Regen altogether

Let's try making a slight heal when we heal a bleeding on one of our limbs:

```csharp
EffectsManager.RegisterEffect<BandageRegeneration>(typeof(Plugin).Assembly, new EffectOptions
{
    DisplayName          = "Bandaged",
    IconFilePath         = "BandageRegeneration.png",
    MedHealTriggers      = { typeof(IBleeding) },   // a bleed was cured -> create effect
    EffectKind           = 0,
    HealthRegenPerSecond = 0.2f,
    Strength             = 1f,
    PersistAcrossRaids   = false,
});
```

The rates are applied while the effect is **Started** and stop by themselves when it
leaves that state (your `DefaultWorkTime` / `WorkTime` decides how long) - so there's nothing to
clean up on your side.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example - Skill buffs + helpers on stim usage

Helpers, events and SkillBuffs all in one.
Any stim that buffs a skill kicks our own effect, and on top of that the character grunts (or says whatever you want).

**Effects/AdrenalSurge.cs**:

```csharp
using EFT.HealthSystem;

public interface IAdrenalSurge : IHealthEffect { }

public class AdrenalSurge : ActiveHealthController.Effect, IAdrenalSurge, IEffectTriggersUIPanel
{
    public override float DefaultWorkTime => 60f;   // how long the skill buff should last (since its our effect) 
}
```

**Plugin.cs**:

```csharp
// Started -> Strength +5, taken back once over
EffectRegistration surge = EffectsManager.RegisterEffect<AdrenalSurge>(typeof(Plugin).Assembly, new EffectOptions
{
    DisplayName        = "Adrenal surge",
    IconFilePath       = "AdrenalSurge.png",
    SkillBuffs         = { [ESkillId.Strength] = 5 },
    PersistAcrossRaids = false,
});

EffectsManager.StimApplied += (controller, usage) =>
{
    // "every stim that buffs skills" - or use usage.TemplateId / usage.BuffsName
    if (!usage.HasBuff(EStimulatorBuffType.SkillRate))
        return;

    surge.Add(controller, EBodyPart.Head);
    EffectsManager.MakeCharacterSpeak(40);      // 40% chance of "ugh"
};
```

**Rather do it by hand?** The plain helpers do the same without registering an effect:

```csharp
EffectsManager.StimApplied += (controller, usage) =>
{
    // your own TemplateID that you'd set
    if (usage.TemplateId != AdrenalineTemplateId)
        return;

    if (!EffectsManager.AddSkillBonus(controller, ESkillId.Strength, 5))
        return;

    // counted exactly like a stim's bonus (walk / sprint speed, inertia, ...)
    int level = EffectsManager.GetSkillSummaryLevel(controller, ESkillId.Strength);

    // take it back later, from your own custom logic/check:
    EffectsManager.RemoveSkillBonus(controller, ESkillId.Strength, 5);
};
```

![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_small.png?raw=true) For anything **time-based**, prefer `EffectOptions.SkillBuffs` from the first snippet - it hands the bonus back while `RemoveSkillBonus` is your responsibility.

**Queries and actions**

```csharp
IHealthController hc = myPlayer.HealthController;

bool shot    = EffectsManager.IsBleeding(hc, EBodyPart.LeftLeg);           // query (bots too)
int  ours    = EffectsManager.GetSkillBonus(hc, ESkillId.Strength);        // only what WE added
int  counted = EffectsManager.GetSkillSummaryLevel(hc, ESkillId.Strength); // ours + every stim's

if (shot)
    EffectsManager.ClearBleeds(hc, EBodyPart.LeftLeg);

EffectsManager.HealPart(hc, EBodyPart.Stomach, 15f);               // heal
```

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) Example - Combat Events

Both combat events tell you everything you need, so no patching on your side:

```csharp
// rush = your EffectRegistration (see the skill buffs example above)

EffectsManager.OnHit += hit =>
{
    if (!hit.IsBallistic || hit.Damage <= 0f) return;   // real bullets and frag only

    rush.Add(hit.Player.ActiveHealthController, EBodyPart.Head);
};

EffectsManager.OnBulletWhizz += whizz =>
{
    if (whizz.ShooterDistance > 80f) return;   // not from a sniper
    if (whizz.Distance >= 5f) return;          // not close enough to matter

    rush.Add(EffectsManager.RaidPlayer.ActiveHealthController, EBodyPart.Head);
};
```

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_quest_small.png?raw=true) More Custom Logic Example

**MedHealTriggers** and **InvalidatedBy** default to **empty lists**.

An empty list simply means "the EffectsManager does nothing here".
If you want your own creation/removal rules, leave them out entirely and use the raw events - or skip events altogether and do with the returned registration handle yourself:

```csharp
// Registration
EffectRegistration reg = EffectsManager.RegisterEffect<MyEffect>(new EffectOptions
{
    DisplayName  = "My effect",
    IconFilePath = "MyEffect.png",
    // MedHealTriggers / InvalidatedBy intentionally omitted 
    RemoveOnBodyPartDestroyed = false,   // optional: handle this yourself too
});

// ...your own logic here
EffectsManager.MedCuredEffect += (controller, effect) =>
{
    // "create it when a med stops a bleed"
    if (effect is IBleeding)
        reg.Add(controller, effect.BodyPart);
};

EffectsManager.LocalEffectStarted += (player, effect) =>
{
    // "remove it when it happens again"
    if (effect is IHeavyBleeding)
        reg.Remove(player.HealthController, effect.BodyPart);
};

EffectsManager.LocalBodyPartDestroyed += (player, bodyPart, damageType) =>
{
    // "remove it when the body part gets blacked out"
    reg.Remove(player.HealthController, bodyPart);
};
```

**Things to know here:**
- `reg.Add` / `reg.Remove` are idempotent, theyskip dead controllers and log their actions - prefer them over raw `AddEffect` / `ForceRemove` calls.
- Effects created or removed manually still raise the EFT's event chain, so **registered effects get automatic penalty refresh exactly like declarative ones** (the EffectsManager reacts to the effect's own start/residue and NOT to who caused it).
- Declarative and manual styles can be mixed freely per effect - for example if you wanna keep `MedHealTriggers` but write a custom removal logic.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/notification_icon_note.png?raw=true) EffectRegistration (returned by RegisterEffect)

- `Find(controller, bodyPart)` - active instance or null
- `Add(controller, bodyPart)` - creates it (idempotent)
- `Remove(controller, bodyPart)` - force-removes it
- `Options`, `EffectType` and `InterfaceType` expose the registration too.

### ![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/notification_icon_note.png?raw=true) Penalty Providers

**Speed** - `EffectsManager.MovementSpeedPenalties.Add(name, provider)`

```csharp
   // return speed fraction or null - no penalty
   Func<IHealthController, float?>
```

**float?** - `1f` = untouched, `0.3f` (for example) = one broken leg (the value is the fraction of normal max speed).

**Ergonomics** - `EffectsManager.ErgonomicsPenalties.Add(name, provider)`

```csharp
   // 0 = no penalty; (-0.1f = -10%)
   Func<IHealthController, float>
```

![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_small.png?raw=true) Values are clamped to `[0.01, 1]`, combined into one factor (strictest wins) and applied live by postfixing `MovementContext.ClampSpeed` (walk) and the `StateSprintSpeedLimit` getter (sprint) - only for the local raid player, so vanilla recalculation can never wipe them and bots are never touched.

![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_small.png?raw=true) Values are summed inside `Player.ErgonomicsPenalty` getter - the sum is never written into EFTs own fields, so EFTs rebuilds cannot wipe it either.

![](https://github.com/harmonyzt/BrokenLimbsDontHeal/blob/main/Preview/icon_foundinraid_small.png?raw=true) Both registries de-duplicate by name (re-Add replaces) and catch provider exceptions instead of letting them leak into game. So if you do anything wrong - don't worry!

How to properly make icons
------------

If you're about to use this API to make a mod and use custom icons, please FOLLOW THESE RULES:
- Health icon dimensions should be 24x22. This is how original icons are made.
- Your image should have 1 pixel margin on the LEFT (1 pixel of transparency).
- Your image should have a 1 pixel border. Look at any (most) effect icon in photo editor and you'll see.
- You can reuse any effect image the game already has (not recommended).

Can't? You can pick an existing health UI icon and redraw anything on top of it, leaving a border untouched -
[Click Here](https://github.com/harmonyzt/EFTEffectManager/blob/main/Media/example_icon.png)

Working with Fika
------------

Since Fika rebuilds every incoming effect via `HealthHelper.EffectActivator`, which needs a registered `NetworkHealthController.Effect`.
Without that class the lookup will fail (the exception will be logged) and the effect **will never appear on other players**.

Every effect needs one extra class - same class name, same marker interface, different namespace, inheriting `NetworkHealthController.Effect`:

```csharp
public interface IRegeneration : IHealthEffect { }

// ActiveHealthController - this is what you register at all times
public class Regeneration : ActiveHealthController.Effect, IRegeneration, IEffectTriggersUIPanel
{
    public override float DefaultWorkTime => 300f;
}

// Fika - use SAME class name, SAME marker interface
namespace MyCoolMod.Network
{
    public class Regeneration : NetworkHealthController.Effect, IRegeneration
    {
    }
}
```

Hand both to the API with one registration:

```csharp
EffectsManager.RegisterEffect<Regeneration>(typeof(Plugin).Assembly, new EffectOptions
{
    DisplayName        = "Regeneration",
    IconFilePath       = "Regeneration.png",
    NetworkEffectType  = typeof(MyCoolMod.Network.Regeneration),
});
```

Limitations and Head-ups
------------
- **Every Fika player must run the same custom effect mods.** Custom effect type codes are assigned in reg order, so a missing or different mod list shifts the codes and effects resolve to the wrong class (or not at all).
- **The network class only mirrors state for the other players clients** - none of your local logic (events, penalties, rates) needs to be duplicated on it.
- **Supports Fika** - if every effect provides its `NetworkEffectType` counterpart - see **Working with Fika** above.
- **PersistAcrossRaids = true + IRestorable** needs an `OfflineHealthController.Effect` counterpart via `OfflineEffectType`. See "Working with Fika" above, to get a reference of how to do that.
- **Marker interface required** - EFT UI identifies effects through their `IHealthEffect` interface - declare one per effect class (EffectsManager also warns if you don't).
- **Use a real body part** - Don't put effects on `EBodyPart.Common`.
- **Icons are your responsibility** - If you don't know how to make icons, look into **"How to properly make icons".**
- **Byte space** - There is only up to 256 registrations custom effect registrations. (for now).
- **Rate effects are body-wide** - health lands on one random body part per tick (vanilla HealthRate stim pattern), so a regen/health loss effect cannot target a single limb Limb-specific rules (like healed-fracture penalties) belong in penalty providers or your own logic.
- **Provider/handler exceptions** are caught and logged under the EffectManager so a broken provider cannot kill the game. Please do a throughout testing before publishing a mod.

Example Setup
------------

### Broken Limbs Dont Heal

Everything that EFT related is declarative - we only keep the effect, its config, the penalty math and the re-break roll on bullet hits.

**Effects/HealedFracture.cs** - the effect itself:

```csharp
public interface IHealedFracture : IHealthEffect { }

public class HealedFracture : ActiveHealthController.Effect, IHealedFracture, IEffectTriggersUIPanel
{
    // can also be custom plugin value, just like everything else
    public override float DefaultWorkTime    => DurationSeconds;
    public override float DefaultDelayTime   => 0f;
    public override float DefaultResidueTime => 0f;
}
```

**Effects/HealedFractureRules.cs** - custom logic (shown only a part of the logic, not the entire file):

```csharp
public static float? GetMovementSpeedFraction(IHealthController hc)
{
    if (!ModConfig.LegPenaltyEnabled.Value) return null;

    int legs = CountHealed(hc, EBodyPart.LeftLeg) + CountHealed(hc, EBodyPart.RightLeg);
    if (legs == 0) return null;

    float percent = Mathf.Clamp(ModConfig.LegSpeedPenaltyPercent.Value, 0f, 95f);
    return Mathf.Max(0.05f, 1f - percent / 100f * legs);   // 15% per healed leg
}
```

**Plugin.cs** - The core part where you register effect:

```csharp
EffectsManager.RegisterEffect<HealedFracture>(typeof(Plugin).Assembly, new EffectOptions
{
    DisplayName     = "Healed fracture",
    IconFilePath    = "HealedFracture.png",      // lives next to YOUR plugin dll
    PersistAcrossRaids = false,                  // recovery belongs to this raid
    MedHealTriggers = { typeof(IFracture) },     // med/stim cured a fracture -> gain the effect
    InvalidatedBy   = { typeof(IFracture) },     // bone re-breaks -> lose it
});

EffectsManager.MovementSpeedPenalties.Add("HealedLegFracture", HealedFractureRules.SpeedFraction);
EffectsManager.ErgonomicsPenalties.Add("HealedArmFracture",    HealedFractureRules.ErgonomicsPenalty);
```

Creation, invalidation, limb-destroy cleanup, icon, UI name and the penalty refresh all happen in API - the mod only keeps its own game rule (for example, the chance to re-break a healed bone when it gets shot).

It can be as complicated as you'd like, with custom events, logic and patches that trigger/set off effects. Or as simple as it can be, go crazy. Do what you wish. Enjoy <3

Installation
------------
Drag and drop the contents of 7z into your root game folder.

{.endtabset}
