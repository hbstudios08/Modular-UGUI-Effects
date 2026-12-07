# Latest handoff: TMP gradient mapping correction

The previous TMP shader used whole-text bounds for all gradient styles. `GradientEffect.mapping` now supports Automatic (metallic TMP = PerCharacter; other TMP styles = EntireGraphic), EntireGraphic, PerCharacter, PerWord and PerLine. The Image shader continues to map the entire Image. `TMPTextEffectAdapter` subscribes to TMP `OnPreRenderText` only for the supported built-in shader and an active mapped gradient. `TMPGradientCoordinates` writes normalized coordinates into the primary glyph UV2 channel using a +2 marker; atlas UV0 and Unity 6 signed SDF scale in UV0.w are unchanged. The shader uses those coordinates only for gradients; shine and dissolve continue using whole-text coordinates. No mesh subdivision. Disabling or changing the mapping detaches and requests TMP regeneration. This uses the Unity 6 TMP vertex layout, not older TMP packages that store scale in UV2.y. Do not combine with other scripts writing UV2. Secondary font materials remain unsupported. PerWord uses TMP word ranges; characters outside them retain per-character mapping. The `LegacyMetallicGold` preset matches the earlier script default palette and screenshot reflection settings (.361/.0616) with other modules disabled. Actual rendering and compilation remain untested; run validation and compare single/multiline text, changing text, masks, toggles, and Image regression in Unity.

# TMP support update

The same `UISpriteEffects` component now supports `Image` and `TextMeshProUGUI` on a Canvas. Requires TextMeshPro (included in recent uGUI packages or installed separately in older Unity versions). Keep the existing TMP font material assigned; the controller supplies a temporary rendering material through `IMaterialModifier`. Do not assign the sprite shader to a TMP font asset. Remove or disable older TMP metallic scripts on the same text.

## Setup

1. Replace the existing UISpriteEffects folder's files in place; preserve existing `.meta` files. Keep the Resources and Shaders directories intact. UISpriteGenerator is unchanged.
2. Select a TextMeshProUGUI object with an SDF font, attach Modular Sprite Effects, set TMP Vertex Color to white, and disable native Color Gradient. Enable Extra Padding in TMP for spatial effects.
3. Apply RoyalGold or RoyalSilver in the effects Inspector. Enable Animate In Editor for moving shine. The gradient is evaluated across the text bounds, including multiline text; it is not repeated per character.
4. Use existing runtime methods such as `ApplyPreset("RoyalGold")`, `SetGlow(Color.yellow, 1.5f, 4f)`, `SetBlur(2f)`, and `PlayParticles("golden_border_trail")`. Particle paths follow the text RectTransform, not glyph contours. For a tight border, size the RectTransform around the text.

## TMP adapter limitations and verification

- Supports primary SDF atlas material in TextMeshProUGUI, not 3D TMP, bitmap fonts, fallback/submesh materials, inline sprites, or secondary material tags. Those secondary materials remain native.
- Dedicated shader evaluates SDF coverage and shared color/gradient/shine/dissolve/pulse functions; glow, outline and blur use bounded SDF threshold changes, shadow and directional blur use small atlas offsets. Effect radii are atlas pixels and capped by the SDF range. Wide glow/outline can clip to glyph quads; Extra Padding helps but is not unlimited. Native outlines/underlays/face textures and other advanced TMP shader effects are not reproduced by the replacement rendering shader. Original font asset/material are not modified.
- Shared preset schema and module API are unchanged. Image baking remains supported; text PNG baking is intentionally unavailable. Native particles remain independent of shader rendering.
- Run Tools > Modular UI > Validate Effects Installation, then visually test text, rich text, font changes, masking, resize, enable/disable, animation and particle border. Test in actual target Unity version/device. No Unity compilation or rendering has been run in the generation environment.

---

# UISpriteEffects — independent Editor + Runtime module

## Installation
Copy this folder under Assets. Keep Resources/ModularUI, Shaders/Includes, Runtime and Editor together. Requires Unity uGUI. Designed for Unity 2022.3+ and Unity 6; no Unity compiler or shader compiler was available to validate this package here. Does not require UISpriteGenerator or UIParticleEngine.

Create a Canvas Image and assign a Full Rect sprite, Image Type Simple, Use Sprite Mesh off, Image Color white. Add **Modular Sprite Effects**. The component manages its own temporary material and leaves Image.material and the source sprite asset unchanged. It modifies the material returned by the preceding UI modifier and copies stencil state. Do not put it on a Mask writer; add it to the masked child. Avoid stacking other material modifiers unless tested. Custom Image shaders are replaced for rendering; they are not combined with this shader.

Use Preview In Editor to toggle static preview. For animated preview enable Animate In Editor while the component Inspector is selected. Runtime animations use unscaled time by default. For normal use leave Shader Override empty. The shader is a Resources asset so it is included in player builds.

## Modules
| Module | Settings |
|---|---|
| Color | tint, replacement amount, saturation, brightness, contrast, global opacity |
| Gradient | vertical, horizontal, radial, angled, four-color metallic reflection, strength and angle |
| Glow | outer radius/intensity, inner intensity, HDR color |
| Blur | approximate 9-tap soft blur or 5-tap directional blur |
| Outline | alpha-neighborhood outline width/color/softness |
| Shadow | offset, alpha, approximate softness |
| Shine | animated or static sweep, angle, width, phase |
| Dissolve | noise cells, amount, edge width/color |
| Pulse | opacity and brightness oscillation |

Shader compositing order is fixed: shadow, glow, outline, styled body, dissolve, global pulse/opacity. C# modules populate independent material properties; module-list order is not shader-layer order. Gradient is applied before color adjustment; replacement color mode intentionally overrides body RGB, while tint mode multiplies it. Tint alpha affects the body; global opacity affects all layers. No full scene/background blur, no bloom dependency, no dynamic rounded-corner mask; geometry is created by the Generator or provided by a sprite.

Spatial radii are source texture texels, not screen pixels. A 12-pixel radius on a 512 px sprite displayed at 256 UI units is around 6 units. The filters are sparse approximations; large radii may show uneven edges and cost more. For Simple Image, expansion adds geometry around the original quad without changing RectTransform size or hit testing. For Sliced/Tiled/Filled or custom sprite mesh, only existing geometry is shaded, so use padding or bake. Atlas sprites must have rotation and tight packing disabled; atlas bounds are clamped to avoid ordinary rectangular neighbor bleeding. Separate-alpha ETC1 sprites, custom UI vertex gamma-space configurations, and arbitrary third-party material/masking effects have not been supported or tested.

## Inspector presets
RoyalGold, RoyalSilver, RoyalPurple, PlayerTurn, Offline, WinnerGold, SoftBlur. Press Apply to load a built-in preset. Save JSON / Load JSON and Save Preset Asset capture all modules, including disabled ones. You may assign an asset to Startup Preset for application each time the component is enabled in Play Mode. Choose Apply Startup Preset for editor preview. Reset Effects restores neutral rendering. Remove a module with ×, add one through the module menu.

## Runtime
```csharp
using UnityEngine;
using ModularUIEffects;

public class PlayerAvatarStyle : MonoBehaviour
{
    public UISpriteEffects effects;

    public void SetTurn(bool active)
    {
        if (active) effects.ApplyPreset("PlayerTurn");
        else effects.ResetEffects();
    }

    public void SetNormal()
    {
        effects.ResetEffects();
    }

    public void SetWinner()
    {
        effects.ApplyPreset("WinnerGold");
    }
}
```
Offline is deliberately gray; use it only for a disconnected player. Other API examples:
```csharp
effects.SetColor(Color.yellow);
effects.SetColor(Color.red, true);
effects.SetGlow(Color.yellow, 1.5f, 10f);
effects.SetGlow(Color.yellow, 0f);
effects.SetBlur(3f);
effects.SetOutline(Color.black, 2f);
effects.SetBrightness(1.2f);
effects.SetSaturation(0f);
effects.SetOpacity(.7f);
effects.SetDissolve(.4f);

var shine = effects.GetOrAdd<ShineEffect>();
shine.enabled = true;
shine.cyclesPerSecond = .5f;
effects.ApplySettings();
```
Call ApplySettings after directly editing public settings. Setters refresh automatically. Use the built-in animation modules for per-frame animation rather than calling a setter every frame, because setters can dirty the UI geometry. `Get<T>()` returns null if absent; `GetOrAdd<T>()` creates a missing module. `Remove<T>()` resets its shader values. `ExportJson()` and `LoadJson(string)` allow settings transport. `ApplyPreset(SpriteEffectPreset)` uses an asset reference; `ApplyPreset(string)` loads a JSON TextAsset or preset asset by filename from Resources/ModularUI/Presets. Names are case-sensitive on some platforms. Presets are local visual settings, not network messages.

## JSON schema
The versioned envelope stores a stable module ID and its serialized data as a JSON string so new module-specific fields need no changes to the core serializer. Example:
```json
{
  "version": 1,
  "modules": [
    {"id": "color", "json": "{\"enabled\":true,\"saturation\":1,\"brightness\":1.1}"},
    {"id": "glow", "json": "{\"enabled\":true,\"radius\":8,\"intensity\":1.5,\"color\":{\"r\":1,\"g\":0.75,\"b\":0.1,\"a\":1}}"}
  ]
}
```
Omitted modules use neutral shader defaults; missing fields inside a known module use its constructor defaults. Duplicate/unregistered IDs reject the preset. The easiest editing workflow is Inspector > Save JSON. Custom module JSON loading requires that the module's ID be registered in the runtime registry.

## Extend without rewriting the core
Each independent module is a public `[Serializable]` subclass of SpriteEffectModule. Implement stable unique `Id`, `Apply(Material,float,bool)` and optionally `Padding` (maximum extra source pixels) and `Animated`. `Apply` must write neutral shader values when `active` is false. Editor discovery uses TypeCache and adds serializable parameterless modules automatically to the Add menu. For player builds/IL2CPP, explicitly register your module and preserve it. Example registration in the custom module:
```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
static void RegisterModule()
{
    SpriteEffectRegistry.Register<MyCustomEffect>();
}
```
A new GPU effect should have its own uniquely named shader properties in both UISpriteEffects.shader and UISpriteEffectsBake.shader, a separate include function, and a call at the desired stage in FxComposite.cginc or FxColor.cginc. Both shaders share those includes. The C# controller, generic Inspector and JSON envelope do not require edits. New GPU features must be registered in the shader explicitly; this is deliberate (fixed order, no runtime shader source generation). The optional shaderOverride must implement the same contract; the included baker only reproduces effects implemented in the shared included bake shader.

## Bake to PNG
Click Bake current look to PNG in the Inspector. Select a new Assets path. The bake shader samples the sprite region and uses the current animation time, adds transparent padding for spatial effects, then exports and imports an RGBA PNG. It does not overwrite the source or modify the source recipe. The output is the base sprite at source pixel resolution, not rendered Canvas dimensions, child text, mask, nine-slicing or CanvasGroup state. It may be larger due to padding; adjust the Image size/pivot if necessary. Use Full Rect, non-rotated sprites. Bake in editor only. The GPU uses a temporary render texture; source texture need not be CPU-readable.

## Mobile
Each styled Image owns one material instance, which can split batches. Neutral Image.color is cheaper if all you need is tint. Use spatial effects selectively (one blur, glow or shadow at a time where possible); a sprite with all modules active costs many texture taps per pixel. Disable preview animation when editing unrelated objects, and bake static designs to PNG when desired. Profile Frame Debugger, GPU time and overdraw on the actual Android/iOS device. No per-frame CPU texture regeneration is performed by the runtime module.

## Validation checklist
Run Tools > Modular UI > Validate Effects Installation. It checks the shader exists/supports the current device, shader property names, module serialization and the seven preset files. Test real rendering after importing: (1) white Image + RoyalGold; (2) toggle/disable/remove modules and verify restoration; (3) PlayerTurn glow and Offline grayscale; (4) Mask and RectMask2D on a parent; (5) save/load a preset and bake PNG; (6) Android/iOS build with a full-rect atlas and compare performance. Unity compilation, shader compilation, masks and mobile performance were not executed in the generation environment.

## Native particle module

Add Particle Effect through Add effect module, choose a particle preset and click Load particles. Enable Animate In Editor for preview. The effect uses a transient stretched child MaskableGraphic, with one combined quad mesh and no Coffee dependency. Its coordinate system is the target Image RectTransform (UI units), not particle world units. Use the existing runtime methods PlayParticles(id), StopParticles(), ClearParticles(), PauseParticles(), ResumeParticles(), RestartParticles(). Stop drains the existing particles; Clear removes them immediately. The particle preset files live in Resources/ModularUI/Particles. Particle settings are included in normal effect JSON exports. PNG baking still captures the sprite shader only, not the animated particles. Particle rendering is foreground and respects ancestor UI masks; it does not blur or inherit the parent sprite shader. The editor animation runs while the effects inspector is active. Existing Coffee components must be migrated manually before removing the plugin. No collision, target attraction or sprite-sheet animation in this initial particle module. Unity compilation and rendering remain untested.

### Optional particle texture override

Select a UI Image or TMP object with Particle Effect. Drag a transparent Texture2D asset into **Particle Texture Override**. Clear the field to restore the JSON textureResource or procedural texture. The scene/prefab reference survives preset changes; it is intentionally not included in portable effect JSON. Use textureResource in JSON for a portable Resources-based reference. The entire texture is sampled, not a sliced sprite rect. Runtime: `effects.SetParticleTexture(texture)` or `effects.SetParticleTexture(null)`. Existing particles change texture on refresh without restarting simulation. Imported textures are never destroyed by the renderer.

## Advanced atmosphere effects

Add `Volumetric Light Effect` or `Lightning Effect` from Add effect module. Both render in a generated child MaskableGraphic and work with Image and TMP targets, independently of the Image/TMP shaders. Enable Animate In Editor for motion. Ray origin and lightning start/end are normalized local RectTransform coordinates (0,0 bottom-left; 1,1 top-right). Ray lengths, lightning thickness/randomness/glow and particle sizes are local UI units. Ray width, spread and rotation are degrees (rotation speed degrees/second). Lightning frequency is geometry changes per second. Restart Animation resets the overlay clock. Both modules can coexist with other effects and particles. `GoldenRays` and `ElectricAura` are full effect presets (ApplyPreset replaces the module list); add modules manually to preserve current styling. Overlay graphics render in front of the owner, are non-raycast, and obey ancestor UI masking. They are not included in sprite PNG baking. Lightning endpoints are normalized positions, not external Transform references. The light is simulated soft rays, not true volumetric scattering; glow is feathered mesh alpha, not HDR bloom.

Smoke and aura are particle presets: `purple_smoke`, `white_smoke`, `golden_mist`, `energy_aura`. Load via the existing particle dropdown or PlayParticles. Smoke uses a generated 128px multi-scale Perlin noise alpha texture. The existing Particle Texture Override retains priority, then JSON textureResource, then procedural texture. Clear the override to use procedural smoke. Smoke uses alpha blending and can be expensive at large sizes or overlapping counts. No extra package is needed. Aura is a ring-emission particle preset; radius is in UI units and is not automatically fitted to the target.

Run Tools > Modular UI > Validate Effects Installation. Test edit/play mode, masking, resolution changes, TMP + legacy gradients, texture overrides and module removal. Actual Unity compilation/rendering not performed in the generation environment.

## Bevel / bezel / extrusion update
- Runtime IDs: `bevel`, `bezel`, `extrusion`; independent modules registered in SpriteEffectRegistry. Defaults unchanged. Shared FxBevel.cginc is used by Image, bake and TMP paths. Image uses sampled alpha, TMP uses SDF threshold; widths are atlas texels, not screen pixels. Outer effects need mesh expansion/transparent padding. TMP effects are limited by glyph atlas padding. Image spatial restrictions (Simple Full Rect, nonrotated atlas) remain. Thick alpha edges and extrusion are approximations, not true geometry; double bezel is a sampled profile. No Unity compile or render test performed.
- New presets: RoyalGoldBezel, DoubleGoldBezel, SilverBevel, EmbossedText, ExtrudedGold.
- Generator adds BakedBevelLayer via existing discovery; settings stored in numeric moduleValues (bevel.*). No runtime dependency. Baked layer supports inner bevel, metal bezel, double bezel and engraved shading, not outer extrusion.
- Test original presets, TMP metallic per-character mapping, masking, particle texture override and new effects before shipping.

## Liquid glass
Add Liquid Glass Effect to an Image or TMP target, or apply ClearLiquidGlass, FrostedLiquidGlass or PurpleLiquidGlass. Presets replace existing modules, so add the module manually to retain other active effects. Glass Backdrop accepts a Texture2D or RenderTexture reference saved on the component, separate from JSON. Empty gives transparent tint and highlights, not background distortion. For refraction assign a texture of the actual background: screen-space mode expects a matching full-screen image, local mode maps the texture to the target rect. Flip Backdrop Y if needed. A RenderTexture must be produced externally by a background-only camera or custom capture; avoid feedback from the glass itself. Overlay Canvas content is not captured automatically. Refraction and frost radii are in backdrop texels. The rim is rectangular/rounded-rect in local coordinates; the sprite/glyph alpha is preserved as a silhouette, not used to compute individual edge normals. Glass is applied after existing styling and before UI clipping; it can alter glow and bevel colors. PNG baking samples a static assigned backdrop using local UV, not the live scene. No changes to Sprite Generator. Test shaders, masking, camera mapping and mobile/WebGL performance in Unity; no Unity runtime test performed.
