# Layout-space Image shader update (V4)

This update starts with Preset Fix V3, merges the multi-selection Inspector, and includes the ten Thulla Amethyst JSON presets. It changes Image geometry and spatial sampling; TMP's SDF rendering remains on its original path. No preset schema migration is needed.

## Setup

- Replace the existing files in place, preserving `.meta` files. Use one UISpriteEffects folder, not a duplicate copy.
- Select the button background Image. Keep Image Type = Sliced, Fill Center = on, Image Color = white, and RectTransform/parent scale consistent. Set Effect Scaling Mode = UI Layout Units and turn on **Expand Effect Mesh** (previously Expand Simple Mesh) for outer glow, outline, shadow, blur and extrusion. Inner bevel/bezel can work without expansion. The serialized `expandSimpleMesh` field is unchanged.
- Set bevel thickness 3, depth 0.35, outline width 1.5, and outline color #D6AC51 as a starting point. Reapply the same preset to matching objects via bulk selection. If a background has a baked gold edge, try Gradient > Preserve Source Edge = 2–4; zero disables it. This only preserves source RGB near alpha boundaries and does not detect gold by hue.
- UI Layout Units uses local RectTransform units (scales with Canvas and parent transform); Texture Pixels restores old texture-based radii; Screen Pixels uses fragment derivatives to approximate fixed output-pixel widths; Relative uses each radius as a percentage of the shorter local mesh dimension (e.g., 3 = 3%). The scaling mode is a component property, not part of JSON module presets. Existing components default to UI Layout Units unless changed.

## Architecture and limits

`ImageEffectGeometry` captures normalized positions and inner/outer UV breakpoints from the actual generated UI mesh. The Image vertex shader receives normalized coordinates in UV1, avoiding object-position-dependent gradient mapping. The shared Image sampling code maps each offset through the piecewise nine-slice layout to sprite atlas UVs. Padding expands supported meshes in the chosen units while keeping RectTransform and hit testing unchanged. The controller enables TexCoord1 on the relevant Canvas and root Canvas. Other custom mesh effects that overwrite UV1 or change geometry after this component can conflict. Screen-pixel padding is estimated from projected local axes, and pixel width is approximate for perspective, skew or rotation. The sparse filters still approximate edge contours; no true distance-field reconstruction is performed.

Layout-space sampling and sliced expansion support Simple quad Images and Sliced Images with Fill Center enabled, with unrotated non-tight atlas sprites. Tiled, Filled, custom sprite meshes and Sliced Images without Fill Center use legacy texture sampling and may clip outer effects. Rotated/tightly packed atlas spatial effects remain disabled. RectMask2D/Mask can still clip effects. Custom shader overrides keep their original sampling path. TMP spatial radii and PNG baking remain atlas/source texture pixels, respectively; PNG baking does not bake the stretched nine-slice layout. The existing Image and TMP material, particle, glass, and atmosphere APIs remain intact.

## Verification in Unity

1. Check Console for compiler/shader errors; run Tools > Modular UI > Validate Effects Installation. Select multiple button backgrounds and confirm bulk editing and Effect Scaling Mode are visible.
2. Test the same sprite/preset on 35x35, 160x50, 300x80 and 600x60 sliced Images; inspect vertical/horizontal gradients, outlines, bevels and shadows. Toggle expansion, resize, and compare with Texture Pixels mode.
3. Switch Game view between 800x600, 1920x1080 and a wide mobile aspect ratio. In UI Layout Units mode, widths should follow Canvas scaling, and in Screen Pixels mode they should stay approximately fixed in rendered pixels. Test nested Canvas, nonuniform scale and clipping.
4. Check Simple and Sliced atlas sprites, small compressed borders, transparent padding, different Pixels Per Unit Multiplier, and dynamic layout. Check TMP metallic text and original particle/JSON workflows for regressions. Test Android/iOS/WebGL separately.

Archive integrity, JSON parsing, source comparisons and CPU-side mapping examples were checked. Unity compilation, shader compilation, actual rendering and performance were not tested in the generation environment.

---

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

Spatial radii follow the Effect Scaling Mode described in the V4 update above. In Texture Pixels mode, a 12-pixel radius on a 512 px sprite displayed at 256 UI units is around 6 units. Filters remain sparse approximations. Mesh expansion supports Simple quads and filled Sliced Images in layout modes; other geometry retains the legacy restrictions. Atlas sprites must have rotation and tight packing disabled; atlas bounds are clamped to avoid ordinary rectangular neighbor bleeding. Separate-alpha ETC1 sprites, custom UI vertex gamma-space configurations, and arbitrary third-party material/masking effects have not been supported or tested.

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

## V5 performance update (first pass)

Add **Modular UI Quality** to one active GameObject in the scene. Set Low for older GPUs; without a manager the original High quality is retained. Low disables live blur and liquid glass, uses four-direction Image samples, limits particles to 15 per emitter and throttles particle, atmosphere and animated material updates to approximately 15 Hz. Medium uses four directions, 40 particles and approximately 30 Hz; High retains eight directions and normal updates. TMP retains its existing shader. Runtime change: `qualityManager.SetQuality(UIEffectsQualityLevel.Low)`. Use one manager only.

Image shader automatically selects a lite variant for compatible color, gradient, shine, pulse and dissolve modules, excluding preserve-source-edge and custom shaders. Glass sampling is compiled out unless enabled. Static modules are not polled for animation every frame; direct module edits should call ApplySettings. Generated procedural particle textures are reference-counted and shared. Culled graphics and disabled canvases suspend animated updates; this is not a general occlusion detector.

**Bake & Optimize** and **Bake & Optimize All** render static visible Simple/filled Sliced Images in UI Layout Units at their current layout dimensions to `Assets/ModularUIBaked`, assign an ordinary sprite, suspend the effect component, and preserve original source sprite and modules. Use Restore Dynamic Effects/Restore Dynamic All to resume editing. The output is a fixed-aspect Simple sprite, not a nine-slice reconstruction. Outer effects beyond the layout rectangle are clipped. Avoid use on resize-sensitive UI, sprite-swap buttons, dynamic effects, custom shaders and TMP. The baker does not deduplicate output files or delete generated assets on Undo. The Inspector may permit bulk module edits on baked objects; restore first for visual changes. Baked PNGs reflect the active quality's enabled effects but use full bake sampling. Check the visual result and restore if needed.

Tools > Modular UI > Performance Analyzer logs component counts and potential costly effects to the Console. It does not report measured GPU time. Dynamic material caching, exact nine-slice rebaking, adaptive device detection, and TMP lite variants remain future work. No Unity compiler or GPU test was run in the build environment. Profile before and after with Unity Profiler and Frame Debugger.

## V6 core rendering optimization (based on Performance V5)

### New component switches (default enabled)
- **Use Vertex Gradient**: compatible static vertical/horizontal Image gradients with no other live styling modules use `ModularUI/VertexGradient`. Gradient RGB and signed strength are interpolated from UV1 vertex data, preserving the original sprite UV0 and vertex tint. The shader samples the sprite once, supports replacement or multiplication and partial strength, and shares material instances when the base UI material is identical. It requires a standard `Image`, default UI material, Simple or Sliced mesh, no external alpha-split texture, no custom material/mesh modifiers, and no source-edge preservation. Neutral Color, particles and independent atmosphere overlays are allowed. Radial/angled/metallic gradients, other active styling effects, custom materials and TMP retain their prior rendering paths. In linear color space gradient endpoints are converted to linear before interpolation. Disable this switch to compare exact legacy colors or investigate UV1 conflicts. No shared material cache is used for the general geometry-dependent shader.
- **Use Cached Edge Field**: compatible Simple and filled Sliced Images in UI Layout Units or Relative mode generate a layout-space signed distance field from the source alpha (0.5 boundary threshold). The field uses the captured nine-slice breakpoints, has transparent padding, and is cached by source sprite, texture, mesh dimensions, UV mapping and quantized edge radius. Both outline and glow reuse one extra texture sample in the cached shader variant. Bevel, bezel, shadow, blur and extrusion retain their existing algorithms. The original alpha-sampling shader remains active while the field is being built and when unsupported. SDF-based softness and glow are approximations; they will not exactly reproduce the previous neighborhood filter, especially on semitransparent textures, low-resolution sprites or very large UI elements. Texture Pixels/Screen Pixels, tight/rotated atlas entries, alpha-split textures and unsupported meshes retain legacy sampling. A 512px maximum field dimension and 16 MiB cached texture budget bound cost; unused fields are evicted when needed, and identical compatible layouts reuse entries. Resizing may create a new field. Generation is debounced and limited to one new build per rendered frame (editor: approximately one per 50ms). Readable small textures can be copied on CPU; other textures need a synchronous GPU readback. This can produce warm-up hitches on old GPUs. If generation fails, the component uses the legacy path; toggling the switch or changing geometry allows a retry. Disable this switch for changing/dynamic source textures (same texture identity does not invalidate the cache), frequently resizing panels or exact legacy edge appearance. The field is runtime-generated, not serialized in JSON or a permanent asset.
- **Use GPU Shine**: Image and TMP built-in shaders read a shared scaled/unscaled runtime clock; the phase no longer requires per-material C# updates when Shine is the only enabled animated material module. A single shared clock uniform is updated once per frame. The editor, custom shaders and combinations with other animated material modules retain the CPU timeline. Offscreen GPU shine continues on the shared timeline (unlike paused CPU animations), and RestartAnimation/LoadJson/ResetEffects reset its origin. Baked snapshots retain the explicit CPU-time evaluation. Other CPU-animated modules now update only their own uniforms, not every static module each tick. Direct runtime changes to module settings should still call ApplySettings.

### Shader routing and diagnostics
- Lite Image shader directly samples the original mesh UVs when no spatial effects require expansion.
- A separate Edge Only shader variant compiles out the heavy blur, bevel, bezel, shadow, extrusion and source-edge preservation paths for compatible Gradient/Shine/Outline/Glow combinations. With a ready distance field, this uses one base sprite sample and one edge-field sample per fragment; other active advanced modules may require further samples. This count is a source-level description, not a measured GPU speedup.
- Existing JSON serialization, bulk selection, quality manager, reversible baking, particle pooling and TMP per-character gradient mapping remain. All 45 bundled JSON files are byte-for-byte unchanged from V5. Full dynamic material sharing is not implemented; only compatible vertex-gradient materials are shared. TMP already uses its existing font SDF for outline/glow; its shader now also supports GPU shine.
- Tools > Modular UI > Performance Analyzer reports shared gradient, cached edge-field, GPU shine and edge-only target counts. The Inspector displays the chosen optimized paths when active. Use UI Layout Units, enable the new switches, and keep the Low quality manager on older hardware. Disable any unused effects. Enable Expand Effect Mesh if the outline/glow should extend outside the sprite.

### Verification and limits
No Unity compiler, live GPU shader compiler, Android/iOS/WebGL build or profiler was available in the generation environment. The C# distance-transform algorithm was mathematically cross-checked using a Python float32 translation against SciPy on 60 inside/outside cases. All 45 existing JSONs were parsed, including their nested module payloads, and checked byte-for-byte against V5. Shader local includes, preprocessor nesting and brace counts were checked. These are structural and mathematical checks, not a Unity compilation test. Test the new shader with UI/Default, nested RectMask2D/Mask, Sliced Images, resize, quality changes, dynamic text, time scale, prefab updates, multiple selection and existing bake/restore. Profile first-open field construction and steady-state rendering separately; switch off the edge cache or use baked sprites if cold-start hitches or edge quality are unacceptable. No performance percentage or FPS gain is guaranteed.

### V7: cached shadow and bevel
Enable Use Cached Edge Field and choose UI Layout Units or Relative on compatible Image components. Shadow, bevel and bezel now reuse the cached signed distance and edge-normal texture. Outline, glow, bevel and bezel share one center lookup; shadow adds one offset lookup. Unsupported layouts and pending cache generation retain legacy sampling. Disable Use Cached Edge Field to compare. Outer effects still need mesh expansion. Shadow and bevel profiles are approximate, particularly on soft-alpha sprites. TMP and the PNG baker retain their existing rendering paths. Unity compilation and GPU timing require local testing.

## V8 — conservative material batching pass

- `SharedEffectMaterialCache` interns immutable render-material snapshots by shader, keywords, declared properties and textures. Per-object working materials remain private; CPU-animated materials and custom shader overrides bypass pooling. Reference counts release unused snapshots.
- `UISpriteEffects.useSharedEffectMaterials` defaults on; single and multi-object Inspector support. `SharedEffectMaterialUsers` reports the number of components holding the same snapshot.
- Normalized mesh UVs permit Lite Images to omit unused geometry uniforms from the cache key. Spatial shaders still require matching layout/edge-field parameters. V7 edge fields and nine-slice calculations are unchanged. TMP pooling is restricted to compatible static styles without entire-text gradients, shine, dissolve or glass.
- `synchronizeGpuShine` is opt-in. Uses the global time origin so matching animated Image shine settings can share snapshots. Independently restarting synchronized shine is intentionally unsupported.
- Performance Analyzer reports candidate canvas/material/texture groups and shared users, not actual draw calls. Use Frame Debugger/UI Details to inspect real batches and ordering/mask splits.
- Remaining work: per-vertex spatial parameter migration, SDF atlas, particle batching, broad TMP material pooling and device profiling. No automatic sprite-atlas creation or GPU benchmarks in this pass. Private working materials remain allocated. Unity compilation/rendering not verified.

## V9 — visual quality recovery and static batching

Edge Rendering Mode defaults to Automatic on existing components. Automatic uses the original eight-direction layout-space sampling for Images with enabled bevel, bezel or extrusion, otherwise permits the cached field. Legacy Quality disables the cached path and low-sample keyword; Optimized Quality permits the new cache for depth effects too. The cache now encodes 16-bit distance in R/A, normals in G/B, uses up to 1024 pixels per axis and half-layout-unit sampling where possible. Memory is capped at the existing 16 MiB budget; generation cost and unsupported/budget fallback remain. Binary alpha thresholding still limits contour accuracy. TMP is unchanged. Enable Expand Effect Mesh for visible extrusion/outer effects. Existing baked sprites are unchanged until restored and rebaked.

For static Images, bake using Bake & Optimize All, then use Tools > Modular UI > Create Baked UI Atlas. The atlas includes the Assets/ModularUIBaked folder, disables rotation and tight packing, and is included in builds. Check its Pack Preview and the Frame Debugger. Atlas packing and matching materials do not guarantee batching across canvas, masks or overlapping graphics. Baking still uses fixed-size Simple Images and can clip outer effects. Dynamic per-object parameter atlas, SDF atlas and dynamic cross-size spatial batching are not implemented. Unity compilation/rendering has not been run.

### V10.0 CPU scheduling
Automatic runtime driver; no scene setup. Static fallback polling is staggered at 0.2 seconds. Call ApplySettings after changing public settings for immediate updates. Profile ModularUI.StatePoll and ModularUI.TickEffects in CPU Timeline. All shaders and presets remain unchanged. Dynamic parameter atlas is deferred.

## V10.1 shared generator integration
The Inspector can open the shared generator/preset browser for one or more components. Install the included UISpriteGenerator folder alongside this package. See `SHARED_GENERATOR_UPDATE.md`. No runtime rendering or batching changes in this update.
