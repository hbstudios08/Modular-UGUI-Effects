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

# Latest handoff: TMP adapter extension

This update supersedes earlier Image-only scope statements below. `UISpriteEffects` supports `Image` and `TextMeshProUGUI`; `Target` remains the Image accessor for compatibility, `TextTarget`, `IsTextTarget` and `TargetRect` are new. The controller still owns the shared modules, animation, presets and material lifetime. `Runtime/Adapters/TMPTextEffectAdapter.cs` copies the original primary SDF atlas and basic face properties into a rendering-only material. `Resources/ModularUI/TMPUIEffects.shader` uses shared `FxColor.cginc` plus `Shaders/Includes/TMPFxSDF.cginc` for SDF compositing. No mesh subdivisions or font asset changes. Existing Image shader is unchanged. Particle renderer now uses TargetRect rather than Image-only Target. Inspector hides sprite baking for text and exposes separate TMP shader override. Validation checks both shaders and existing presets. TMP package dependency is required. Primary SDF atlas only; fallback fonts, inline sprites, secondary materials, 3D TMP, native advanced shader effects and text baking are out of scope. Spatial effects are bounded by glyph padding. See README for setup and manual tests. Unity compilation and visual tests are pending; do not claim they passed. Preserve `.meta` files, preset IDs, public APIs and existing modules.

---

# AGENTS.md — Modular UI Toolkit

## 1. Mission and scope

Maintain and extend the existing Unity Modular UI Toolkit for the Thulla mobile multiplayer card game. The toolkit must remain reusable in other Unity projects. Preserve the two independent modules: **UISpriteGenerator** (Editor-only asset authoring) and **UISpriteEffects** (uGUI styling in Editor and Runtime). Do not merge them or introduce a runtime dependency on the generator. Native UI particles are now part of UISpriteEffects. The legacy Coffee engine, TextMeshPro styling and Photon Fusion gameplay remain separate migration concerns.

Target Unity 2022.3 LTS / Unity 6-style projects using uGUI (`com.unity.ugui`). The actual project version and render pipeline must be checked before relying on version-specific APIs. The optional `com.unity.2d.sprite` package enables automatic sheet slicing. No cloud service, AI API, third-party shader or network synchronization is required.

## 2. Resume protocol (read first)

1. Read this file, both module READMEs and the current source files relevant to the requested change. Treat the repository, not historical chat snippets, as the source of truth.
2. Check `git status --short`, current branch and recent commits if Git is available; preserve unrelated user modifications and Unity `.meta` files. Locate actual module paths rather than assuming a fixed project layout.
3. Inspect `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, Console/compiler errors and affected assets if available. Do not invent a Unity version or assume a successful import.
4. Identify whether the change belongs to generator, sheet generator, runtime effects, shader, or editor baker. Prefer extending one module rather than altering shared controllers.
5. Make the smallest coherent change, retaining public APIs, serialized field names, module IDs and existing preset behavior. Add migration handling if a breaking change is unavoidable.
6. Validate the changed code and its integration points. Run actual Unity compilation/tests when available; otherwise distinguish static inspection from executed tests and give exact manual verification steps.
7. Report files changed, behavior, compatibility, tests run, failures and next actions. Update the relevant README and the handoff record in section 12 for architectural changes or unfinished work.

Do not overwrite the toolkit with a new implementation merely to fix an isolated bug. Do not claim that code was compiled, shaders rendered, or performance measured without evidence.

## 3. Source map and dependency direction

Paths below are relative to the toolkit distribution root (typically copied under the project's Assets directory). The two folders can be installed independently.

```text
UISpriteGenerator/                         namespace ModularUISprites
  README.md
  Editor/
    SpriteRecipe.cs                       settings and extension values
    SpriteModules.cs                      interfaces, discovery, math
    BuiltinShapes.cs                      geometry / signed distances
    BuiltinFills.cs                       color sampling
    SpriteRendererCore.cs                 CPU renderer and compositing
    SpriteExport.cs                       PNG + TextureImporter
    SpritePresets.cs                      built-in recipes
    UISpriteGeneratorWindow.cs            authoring UI / live preview
    ExampleStripeFill.cs                  extension example
    SpriteGeneratorValidation.cs
    Sheets/
      SpriteSheetModules.cs                settings, interfaces, frame transform
      BuiltinSheetAnimations.cs            animation implementations
      SpriteSheetRenderer.cs               frame generation / sheet composition
      SpriteSheetExporter.cs               slicing + optional AnimationClip
      SpriteSheetWindow.cs                 preview / export UI
UISpriteEffects/                           namespace ModularUIEffects
  README.md
  Runtime/
    Core/SpriteEffectModule.cs             base class and registry
    Core/UISpriteEffects.cs                controller, material and mesh lifecycle
    Modules/                               Color, Gradient, Glow, Blur, Outline,
                                           Shadow, Shine, Dissolve, Pulse
    Presets/SpriteEffectPreset.cs          versioned JSON / ScriptableObject
  Resources/ModularUI/
    UISpriteEffects.shader                 runtime shader (Resources inclusion)
    Presets/*.json                         seven built-in presets
  Shaders/Includes/
    FxSampling.cginc
    FxColor.cginc
    FxComposite.cginc
  Editor/
    EffectModuleDiscovery.cs
    UISpriteEffectsInspector.cs
    SpriteEffectsBaker.cs
    SpriteEffectsValidation.cs
    Shaders/UISpriteEffectsBake.shader
```

Dependency flow:

```text
Generator window -> SpriteRecipe -> modules -> CPU renderer -> PNG / Sprite
Sheet window -> SpriteSheetProject -> animation modules + renderer -> sheet / clip
                                          
Any imported or generated Sprite -> uGUI Image -> UISpriteEffects
                                  -> effect modules -> material uniforms
                                  -> runtime shader + shared includes -> Canvas
                                  -> optional Editor baker -> new PNG / Sprite
```

The integration boundary is a normal Unity Sprite asset, not a direct C# reference. Generator assets are usable without effects, and effects work on independently imported sprites. The baker creates a new asset; it does not rewrite the generator recipe or the original PNG.

## 4. Module 1 — generator architecture

All generator C# stays under Editor. The generator uses CPU pixel rendering only during authoring. Public serializable `SpriteRecipe` is the editable source of truth; PNG files do not store the recipe. Save JSON alongside important authored assets. Use white or grayscale masks for dynamic styling and fully colored recipes for inexpensive baked assets.

Extension contracts (in `SpriteModules.cs`):

```csharp
public interface ISpriteShape {
    string Name { get; }
    float Distance(Vector2 p, Vector2 half, SpriteRecipe r);
}
public interface ISpriteFill {
    string Name { get; }
    Color Sample(Vector2 uv, SpriteRecipe r, bool border);
}
public interface ISpriteLayer {
    int Order { get; }
    Color Apply(Color below, PixelContext p, SpriteRecipe r);
}
public interface ISpriteModuleGUI {
    void DrawSettings(SpriteRecipe recipe);
}
```

- Implement public concrete parameterless classes. Editor `TypeCache` discovers them automatically. Use unique, stable names (serialized in recipes). Shape/fill instances are shared; keep them stateless and store user settings in the recipe.
- Shapes return signed distance: negative inside, positive outside. Coordinates are local to the sprite; fill UV origin is bottom-left. Use `SpriteMath.Coverage` and `SpriteMath.Over` rather than inventing incompatible blending.
- Layers run by `Order` then class name. Built-in order: shadow 0, glow 10, body/border 20. Custom layers should expose their own enable controls and return the input unchanged when disabled.
- Implement optional `ISpriteModuleGUI` to display module controls. Use namespaced numeric keys via `r.Get(key, fallback)` / `r.Set(key,value)`; JSON stores them in `moduleValues`. Shape/fill GUIs show for selected modules; layer GUIs always appear. Complex/string settings need an explicit schema extension.
- For new presets, extend `SpritePresets` or save recipe JSON. Disk JSON is manually loaded; it is not automatically added to the built-in dropdown.

Existing design limits: 2048 px per dimension for individual sprites; preview max dimension 384. SDF approximations on non-square shapes can yield uneven border thickness. Glow/shadow need transparent padding. Nine-slice is manually configured in left,bottom,right,top pixel order; gradients stretch in the center. Gold Coin is a metallic disk, not embossed artwork. No text generation.

### Add a fill example

```csharp
using UnityEngine;
using UnityEditor;
namespace ModularUISprites
{
    public sealed class CheckerFill : ISpriteFill, ISpriteModuleGUI
    {
        public string Name => "Checker";
        public Color Sample(Vector2 uv, SpriteRecipe r, bool border)
        {
            float n = r.Get("checker.count", 8f);
            int i = Mathf.FloorToInt(uv.x*n) + Mathf.FloorToInt(uv.y*n);
            return i % 2 == 0 ? r.top : r.bottom;
        }
        public void DrawSettings(SpriteRecipe r)
        {
            r.Set("checker.count", EditorGUILayout.Slider("Count", r.Get("checker.count",8f),2f,32f));
        }
    }
}
```

Add a new file in Editor; do not add a switch to the main window. Verify discovery, preview, export and JSON round trip.

## 5. Sprite-sheet subsystem

The sheet window is independent of the single-sprite window; it copies a recipe and stores `SpriteSheetProject { recipe, sheet }`. `SpriteSheetSettings` includes frame count, columns, gap, margin, FPS, loop, animation ID, optional autoSlice and AnimationClip settings, curves and extension values. Animation modules are discovered via TypeCache:

```csharp
public interface ISpriteSheetAnimation {
    string Name { get; }
    void Evaluate(float phase, SpriteSheetSettings settings, ref SpriteFrameTransform frame);
}
public interface ISpriteSheetAnimationGUI {
    void DrawSettings(SpriteSheetSettings settings);
}
```

`SpriteFrameTransform.Identity` initializes scale, opacity, tint and shineColor. Existing animations: Pulse, Rotation, Scale, Fade, Shine, Color Transition, Burst and Custom Curves. Burst is scale/fade, not particle simulation. Loop samples exclude the duplicate endpoint; non-loop samples include it. Keep custom curves loop-compatible when requested. Use sufficient source padding and square frames for rotation.

Sheet export supports up to 4096 px per dimension or device maximum. Frame ordering is top-left row-major. The optional reflection adapter uses modern Sprite Editor Data Provider APIs. Do not use the removed `TextureImporter.spritesheet` setter. If automatic slicing is unavailable, export PNG and instruct manual Grid by Cell Size with frame dimensions, margin as offset, gap as padding; remove unused final-row cells. AnimationClip export targets Image or SpriteRenderer `m_Sprite` and requires successful slicing. Use Unity's native Sprite Atlas for packing; do not add a second atlas packer without a real requirement.

## 6. Module 2 — runtime effects architecture

`UISpriteEffects` is a `BaseMeshEffect` and `IMaterialModifier` for uGUI `Image`. It owns a temporary material rather than replacing `Image.material` or editing shared material assets. `[SerializeReference] public List<SpriteEffectModule> modules` stores polymorphic effect settings. `Target` and `ActiveSprite` resolve the current Image and override sprite.

Lifecycle responsibilities:
- `Refresh()` / `ApplySettings()` update shader properties and mark UI geometry/material dirty when necessary. Setters refresh automatically. Use direct field edits followed by `ApplySettings()`; avoid calling refreshing setters every animation frame.
- `GetModifiedMaterial()` resolves the runtime shader, creates/reuses a per-image material, copies relevant UI stencil/color state, configures sprite UV bounds and local rectangle, resets previously applied modules and applies current modules. Do not mutate shared UI materials.
- `ModifyMesh(VertexHelper)` expands eligible four-vertex Simple Image geometry to accommodate spatial effects. Padding is based on enabled module `Padding`, capped at 64 source texels, plus a small margin. RectTransform and hit testing remain unchanged.
- `Update()` tracks relevant changes and advances animated modules using scaled/unscaled time. Edit-mode animation requires preview and animation settings; use the existing lifecycle rather than adding unrelated global update loops.
- Disable/destroy must release owned temporary material and restore normal rendering. Do not leak textures, materials or render targets. Module removal/disable must reset shader state.

Public extension base:

```csharp
[Serializable]
public abstract class SpriteEffectModule
{
    public bool enabled = true;
    public abstract string Id { get; }
    public virtual bool Animated => false;
    public virtual float Padding => 0f;
    public abstract void Apply(Material material, float time, bool active);
}
```

All modules must use unique stable IDs. When `active` is false, write neutral shader values (do not just return). `Padding` is maximum additional extent in source pixels, not screen/UI units. `Animated` tells the controller animation is needed. Built-in modules are registered in `SpriteEffectRegistry`; Editor discovery uses TypeCache for the Add menu. Custom modules need explicit runtime registration and preservation for IL2CPP stripping. Example registration inside the module:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
static void RegisterModule()
{
    SpriteEffectRegistry.Register<MyCustomEffect>();
}
```

Use a parameterless serializable concrete class; preserve type/constructor as necessary with Unity preservation mechanisms. No runtime assembly scanning dependency. The generic Inspector and JSON envelope should not need a new special case for each effect.

### Public API to preserve

```csharp
using ModularUIEffects;
// effects is a UISpriteEffects reference
// examples (not a standalone script)
effects.ApplyPreset("RoyalGold");
effects.SetColor(Color.red, true); // replacement; false is multiply tint
effects.SetBrightness(1.2f);
effects.SetSaturation(0f);
effects.SetOpacity(.7f);
effects.SetGlow(Color.yellow, 1.5f, 10f);
effects.SetBlur(3f);
effects.SetOutline(Color.black, 2f);
effects.SetDissolve(.4f);
var shine = effects.GetOrAdd<ShineEffect>();
shine.enabled = true;
shine.cyclesPerSecond = .5f;
effects.ApplySettings();
effects.Remove<ShineEffect>();
effects.ResetEffects();
```

Also retain `Get<T>()`, `ExportJson()`, `LoadJson(string)`, `ApplyPreset(SpriteEffectPreset)`, `RestartAnimation()` and `CreateSnapshotMaterial(float)` for consumers and tooling.

## 7. GPU contract and adding new effects

Runtime shader: `Resources/ModularUI/UISpriteEffects.shader`. Bake shader: `Editor/Shaders/UISpriteEffectsBake.shader`. Shared includes: `FxSampling.cginc`, `FxColor.cginc`, `FxComposite.cginc` under `Shaders/Includes`. Keep these relative paths intact. The Resources location ensures runtime shader inclusion. Do not replace with only a `Shader.Find` lookup that may fail in builds.

C# module-list order does NOT control the GPU layer order. Current fixed compositing: shadow -> glow -> outline -> styled body -> dissolve -> global pulse/opacity. Gradient precedes color adjustment. Replacement color overrides body RGB; tint multiplies. Tint alpha affects body, global opacity affects all layers.

To add a GPU feature:
1. Define serializable module and stable ID; implement active and neutral property writes, `Padding` and `Animated` if relevant.
2. Register/preserve the module for runtime preset loading. Verify Editor discovery.
3. Add matching properties to both runtime and bake shaders; keep types/defaults consistent. Put feature function in a suitable include (or new include) and call at the desired fixed compositing stage.
4. Preserve sprite-region UV bounds, texture alpha, UI tint, stencil and clipping behavior; verify blend/output conventions in existing code before changing them.
5. Update validation checks, docs and a sample preset; test live and baked output, disable/remove/reset, mask behavior and mobile cost.

Shader effects are approximate local texture filters (soft blur 9 taps, directional blur 5 taps), not full-screen bloom or background blur. Spatial radius is source texels. Avoid large or stacked sampling effects on mobile. Per-image material instances can reduce batching. Use native Image.color for simple tint and bake static looks. No per-frame CPU texture generation.

## 8. Presets and serialization

Keep stable serialized names and existing IDs. Runtime JSON is **not** the generator recipe schema or the particle engine schema. Its version 1 envelope contains an array of stable IDs and escaped serialized module JSON strings:

```json
{
  "version": 1,
  "modules": [
    {"id":"color","json":"{\"enabled\":true,\"brightness\":1.1,\"saturation\":1}"},
    {"id":"glow","json":"{\"enabled\":true,\"radius\":8,\"intensity\":1.5}"}
  ]
}
```

`EffectPresetData.Read/Write` uses JsonUtility and `SpriteEffectRegistry.Create`; read uses `FromJsonOverwrite` on initialized module instances. Missing fields retain module defaults; omitted modules are neutral. Duplicate IDs, unknown IDs and unsupported versions reject the preset. Do not silently discard unsupported data. `SpriteEffectPreset` ScriptableObject stores the JSON string and supports startup application. Built-in resource filenames: RoyalGold, RoyalSilver, RoyalPurple, PlayerTurn, Offline, WinnerGold, SoftBlur. Preserve exact capitalization for platform compatibility. Use Inspector Save JSON / Load JSON / Save Preset Asset for new designs.

## 9. Installation, normal workflow and limitations

- Install each folder once under Assets, preserving existing `.meta` files on updates. Avoid duplicate classes from old packages. Keep Runtime free of UnityEditor references; keep editor tooling in Editor folders (or explicitly editor-only assemblies if refactoring).
- Open **Tools > UI Sprite Generator**; load White Button Mask, White Border Mask or White Spark Mask for dynamic styling, customize and export. Save the JSON recipe. For sheets use **Tools > UI Sprite Sheet Generator**.
- Assign a Full Rect sprite to a Canvas Image, Image Type Simple, Use Sprite Mesh off, Image Color white. Add **Modular Sprite Effects**, apply a preset, edit modules. Enable Preview In Editor; Animate In Editor for selected-object animation.
- Effects support uGUI Image only. TMP, UI Toolkit, SpriteRenderer, full background blur and dynamic rounded-corner masks are not implemented. Geometry comes from the sprite/generator. Do not promise independent removal of baked-in glow/color.
- Sliced/Tiled/Filled/custom mesh images do not auto-expand. Use padded sprites or baked effects. Disable atlas Allow Rotation and Tight Packing; rotated/tightly packed sprites disable spatial filters. Use the effect on a masked child, not the Mask writer itself. Custom preceding shaders are replaced, not combined. Separate-alpha ETC1 and arbitrary material modifier combinations are unsupported/untested.
- Bake current look to PNG captures source sprite at source pixel resolution and a single animation phase, with transparent padding when necessary. It excludes child text, CanvasGroup state, parent clipping, nine-slice layout and entire UI composition. Source need not be CPU-readable. Do not overwrite original sprites.

## 10. Validation / definition of done

Run **Tools > Modular UI > Validate Generator Installation** and **Validate Effects Installation** after import. These are smoke/structure checks, not a substitute for Unity compilation or rendering tests. Use Unity batchmode or Test Runner if a compatible installation/project is available. Capture errors with file, line and reproduction; never suppress exceptions as a substitute for fixing root cause.

Generator regression checklist:
- [ ] No C# compile errors or duplicate types; original and neutral presets load.
- [ ] Shape/fill/layer preview matches exported PNG; transparent edges and nine-slice importer settings are correct.
- [ ] Recipe JSON round-trip preserves extension parameters; custom module discovered without window changes.
- [ ] Sheet frame dimensions, margin/gap, ordering, looping and preview match export.
- [ ] Auto slicing with 2D Sprite package, manual fallback without it, and optional AnimationClip playback tested.

Effects regression checklist:
- [ ] Runtime and bake shaders compile; all properties match module expectations.
- [ ] White Image + RoyalGold, PlayerTurn, Offline and other presets visibly work.
- [ ] Disable/remove/reset restores neutral values; original sprite/material remain unchanged; no resource leaks on enable/disable/destroy.
- [ ] Preset save/load, custom module runtime registration, startup preset and malformed input behavior tested.
- [ ] Simple Image glow stays aligned across Canvas scaling; pivot, resize and sprite swaps tested.
- [ ] Stencil Mask and RectMask2D on parent, atlas neighbor isolation, padded/sliced behavior tested.
- [ ] Bake creates correct transparent PNG, preserves source, matches supported live effects.
- [ ] Android/iOS build (including IL2CPP), Frame Debugger, GPU time and overdraw checked on representative devices.

Current status: previous package generation performed source/structure and archive checks, not actual Unity compilation, shader rendering or mobile performance tests. All unchecked items above are open until verified in a real Unity project. This handoff does not change any source code or certify any feature.

## 11. Engineering conventions and extension priorities

Prefer public Inspector-configurable fields, small focused files, stable names, clear API calls and exact integration instructions. Keep comments in new C# minimal; explain architecture in documentation instead. Do not introduce a new dependency for simple effects. Avoid duplicate engine copies, unnecessary events in game integration code, allocations per frame, shared material mutation or network synchronization for local UI effects. Retain existing component and preset names for serialized Unity scenes.

Recommended future work (not implemented or verified by this handoff): first compile and validate both modules in the actual project; fix issues one at a time. Then improve GPU cost/quality, add automated EditMode and PlayMode regression tests, and extend module interfaces only for demonstrated use cases. Possible later features include better gradient controls, additional shape/fill/animation modules, dedicated TMP styling, dynamic shape masks and batch baking. Do not treat these as existing features or implement them without a request. Keep TMP and UIParticle integration as separate adapters if needed.

## 12. Handoff record

Update this section when a session changes behavior, fixes a bug or leaves work incomplete. Do not mark a test passed without executing it.

- Baseline: ModularUI_Toolkit distribution containing UISpriteGenerator V2 and UISpriteEffects; source tree and module READMEs inspected for this document.
- Last change: added AGENTS.md architecture and continuation guidance only; no C# / shader / preset changes.
- Current blocker: no Unity execution results are available for the baseline package.
- Next concrete action: import once into the Thulla project, run both validation menu commands, check the Console, and test a White Button Mask with RoyalGold before expanding functionality.
- Future session log template: date / goal / files changed / decisions / tests executed and results / remaining issues / next step.


## Native particle module handoff

Added `Runtime/Modules/ParticleEffect.cs` (stable ID `particles`) and `Runtime/Particles/{ParticleSettings,ParticleSimulation,UIParticleGraphic,UIParticleEngine}.cs`. The controller owns a transient child MaskableGraphic via the namespaced engine, with a combined mesh and target-rect UI coordinates. Existing material modules and generator are unchanged. Native presets reside under `Resources/ModularUI/Particles`; old Coffee presets were converted to UI units, not supported verbatim. Runtime API: PlayParticles, StopParticles, ClearParticles, PauseParticles, ResumeParticles, RestartParticles. No Coffee dependency in new module. Do not uninstall Coffee until all existing scene/prefab/gameplay references are migrated. Test edit/play lifecycle, mask behavior, path alignment across aspect ratios, preset round-trip, shader effects plus particles, and removal/disable/reset. Sprite baking excludes particles. Collision, attraction, and sprite-sheet particles are not implemented. Unity compile and rendering not executed.

## Particle texture override update

- `UISpriteEffects.particleTextureOverride` is a serialized Texture2D reference on the owner, independent of effect JSON. It persists across particle preset loads. `SetParticleTexture(Texture2D)` refreshes immediately; null restores preset behavior.
- `UIParticleEngine.Sync` forwards the override to `UIParticleGraphic.Configure`. Resolution order: assigned texture, JSON textureResource, procedural texture. Cache includes the object reference. Only generated textures are destroyed.
- Inspector retains automatic JSON particle preset discovery from ParticlePresetFix and exposes the override whenever a ParticleEffect exists. No changes to shaders, TMP mapping or simulation. Whole Texture2D UVs are used; sprite atlas subrects are not supported by this field.
- Unity compile and visual testing pending: assign two textures, clear override, switch presets, verify prefab persistence, Image/TMP and no texture asset destruction.

## Handoff: atmosphere effects

Base: UISpriteEffects_TMP_GradientFix.zip with ParticleTextureOverrideFix.zip overlaid. Preserve the existing TMP mapping, particle override, and automatic preset discovery. New modules `VolumetricLightEffect` (`volumetric_light`) and `LightningEffect` (`lightning`) register in SpriteEffectRegistry; they deliberately do not modify the Image or TMP shaders. Their public fields serialize with the existing EffectPresetData system. `AtmosphereRenderer` owns a single generated non-raycast child `AtmosphereGraphic` and synchronizes it from UISpriteEffects.Refresh, ticks it from Update, resets its clock from RestartAnimation, and releases it on disable/destroy. `AtmosphereGraphic` emits soft ray quads and seeded lightning strips/branches with feathered alpha glow. Coordinates are local UI units or normalized RectTransform positions. No custom lighting pipeline or third-party dependency. `SmokeTextureGenerator` provides a 128px procedural alpha texture via UIParticleGraphic; preserve existing texture selection priority and ownership cleanup. New resource presets GoldenRays, ElectricAura, purple_smoke, white_smoke, golden_mist, energy_aura. Full effect presets replace the module list; particle presets do not. Overlay graphics are not baked to PNG. True volumetric scattering, HDR bloom, external Transform lightning endpoints and 3D lighting are out of scope. Unity compile and visual regression tests remain pending; test image/TMP, mask/RectMask2D, edit/play, preset switching, texture clearing, disable/remove and mobile/WebGL overdraw before release.

## Bevel / bezel / extrusion update
- Runtime IDs: `bevel`, `bezel`, `extrusion`; independent modules registered in SpriteEffectRegistry. Defaults unchanged. Shared FxBevel.cginc is used by Image, bake and TMP paths. Image uses sampled alpha, TMP uses SDF threshold; widths are atlas texels, not screen pixels. Outer effects need mesh expansion/transparent padding. TMP effects are limited by glyph atlas padding. Image spatial restrictions (Simple Full Rect, nonrotated atlas) remain. Thick alpha edges and extrusion are approximations, not true geometry; double bezel is a sampled profile. No Unity compile or render test performed.
- New presets: RoyalGoldBezel, DoubleGoldBezel, SilverBevel, EmbossedText, ExtrudedGold.
- Generator adds BakedBevelLayer via existing discovery; settings stored in numeric moduleValues (bevel.*). No runtime dependency. Baked layer supports inner bevel, metal bezel, double bezel and engraved shading, not outer extrusion.
- Test original presets, TMP metallic per-character mapping, masking, particle texture override and new effects before shipping.

## Liquid glass
Add Liquid Glass Effect to an Image or TMP target, or apply ClearLiquidGlass, FrostedLiquidGlass or PurpleLiquidGlass. Presets replace existing modules, so add the module manually to retain other active effects. Glass Backdrop accepts a Texture2D or RenderTexture reference saved on the component, separate from JSON. Empty gives transparent tint and highlights, not background distortion. For refraction assign a texture of the actual background: screen-space mode expects a matching full-screen image, local mode maps the texture to the target rect. Flip Backdrop Y if needed. A RenderTexture must be produced externally by a background-only camera or custom capture; avoid feedback from the glass itself. Overlay Canvas content is not captured automatically. Refraction and frost radii are in backdrop texels. The rim is rectangular/rounded-rect in local coordinates; the sprite/glyph alpha is preserved as a silhouette, not used to compute individual edge normals. Glass is applied after existing styling and before UI clipping; it can alter glow and bevel colors. PNG baking samples a static assigned backdrop using local UV, not the live scene. No changes to Sprite Generator. Test shaders, masking, camera mapping and mobile/WebGL performance in Unity; no Unity runtime test performed.

## V5 first performance pass
- UIEffectsQuality: one optional active scene manager; no manager preserves High. Low/Medium throttle animation and particles, cap particles, and reduce Image sample directions. Low disables blur and glass without altering JSON.
- Image shader uses local variants MODULAR_FX_LITE, MODULAR_FX_LOW_SAMPLES, MODULAR_FX_GLASS. Existing V4 layout mapping retained. TMP shader remains unchanged.
- Particle textures pooled by procedural kind with reference counting; hidden/culled graphic animation suspended; animation module scan cached at Refresh.
- UIEffectsOptimization provides reversible fixed-size static Image baking and bulk baking. Original sprite/type/material/color and effect modules retained; layout exterior clipped; no nine-slice preservation. Restore before editing. Performance Analyzer logs heuristic candidates.
- Do not claim full material caching, deduplication, automatic hardware detection, or Unity compilation. Dynamic materials still contain per-object geometry and must not be shared indiscriminately. Profile on actual devices.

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

## V7 cached shadow, bevel and bezel (based on V6.1)

The Image edge cache packs signed distance in R and normalized inward distance gradient in G/B. The existing RGBA32 format and 16 MB budget remain unchanged. Cache radius now includes shadow offset/softness, bevel thickness and bezel thickness; the layout key still distinguishes size and slice mapping. Cached outline/glow/bevel/bezel share the center lookup, and shadow uses one offset lookup. When cache is absent or invalid, legacy sampling remains active, including while a cache is being generated. Edge-only shader variant is eligible for shadow/bevel/bezel only with a valid cache. Existing toggles, JSON, TMP and baking are retained. Set Use Cached Edge Field on, UI Layout Units (or Relative), and expand mesh for outer effects. The SDF shadow uses a smooth distance ramp, not the old sampled blur; bevel lighting and double bezel profiles are approximations. Soft alpha silhouettes use a 50% threshold. First-use cache generation may hitch; packed normals add CPU preparation, not GPU texture bytes. Test simple/sliced images at multiple dimensions, compare all bevel styles and shadow offsets, cache toggle, masks, resize, quality changes, baking, and GPU timing on target hardware. No Unity compilation or hardware benchmark was performed.

## V8 — conservative material batching pass

- `SharedEffectMaterialCache` interns immutable render-material snapshots by shader, keywords, declared properties and textures. Per-object working materials remain private; CPU-animated materials and custom shader overrides bypass pooling. Reference counts release unused snapshots.
- `UISpriteEffects.useSharedEffectMaterials` defaults on; single and multi-object Inspector support. `SharedEffectMaterialUsers` reports the number of components holding the same snapshot.
- Normalized mesh UVs permit Lite Images to omit unused geometry uniforms from the cache key. Spatial shaders still require matching layout/edge-field parameters. V7 edge fields and nine-slice calculations are unchanged. TMP pooling is restricted to compatible static styles without entire-text gradients, shine, dissolve or glass.
- `synchronizeGpuShine` is opt-in. Uses the global time origin so matching animated Image shine settings can share snapshots. Independently restarting synchronized shine is intentionally unsupported.
- Performance Analyzer reports candidate canvas/material/texture groups and shared users, not actual draw calls. Use Frame Debugger/UI Details to inspect real batches and ordering/mask splits.
- Remaining work: per-vertex spatial parameter migration, SDF atlas, particle batching, broad TMP material pooling and device profiling. No automatic sprite-atlas creation or GPU benchmarks in this pass. Private working materials remain allocated. Unity compilation/rendering not verified.

## V9 quality recovery
- EdgeRenderingMode Automatic preserves legacy eight-direction shading for depth modules; LegacyQuality forces legacy; OptimizedQuality permits cached depth shading. Keep cache optional and preserve V4 layout mapping.
- Cache encodes 16-bit distance in R/A, normals G/B. Decode with (256*r+a)/257. Max axis 1024, 16 MiB budget retained. Binary mask remains approximate. Do not claim verified visuals or FPS.
- BakedUIAtlas editor menu creates an atlas for the baked sprite folder, not a dynamic SDF atlas. Baked sprites still have fixed aspect and may clip outer effects. Dynamic parameter atlas and cross-size spatial batching remain future work.

## V10.0 CPU scheduling pass
Runtime driver registers active components, ticks one shared GPU clock, checks dirty flags each frame, staggers fallback state polling at 0.2 seconds, and ticks CPU animations/overlays only when needed. Editor preview retains its original per-component update. Explicit ApplySettings/Refresh remains immediate. Geometry material-key checks are skipped when geometry and edge reference are unchanged. Profiler markers: ModularUI.StatePoll and ModularUI.TickEffects. No shader or preset changes. GPU parameter atlas, dynamic SDF atlas and cross-configuration batching are not implemented in this pass. Unity compilation and performance testing required.

## V10.1 shared generator integration
- Combined distribution contains UISpriteEffects V10 CPU and UISpriteGenerator Bevel. Both required for editor integration; runtime renderer unchanged.
- SharedSpritePresets recognizes generator recipes, legacy effect-stack JSON, particle JSON and SpriteEffectPreset assets. Generator recipes embed effectJson, effectTime, glassBackdropGuid and allowOmitLiveEffects. Preserve original JSON schemas and resources.
- GeneratorRuntimeEffects renders 13 supported shader module types using the existing editor bake shader at a static time. Keep native CPU layers and shader modules separate. No live overlay simulation; require explicit export omission, preserve overlays for live application.
- Generator has shared browser, module property editing, legacy effect JSON export, and live application to linked or selected targets. Base-only generation creates a new PNG and assigns it to Images before applying modules; never replace original sprite assets silently.
- Unity-side menu Validate Shared Generator Presets tests load/roundtrip/render dimensions; actual visuals require Unity. See SHARED_GENERATOR_UPDATE.md.

### V10.1.1 generator correction
Shared generator settings must remain editable: use HideInHierarchy | DontSave, not HideAndDontSave. White mask base is selected when loading runtime effect presets; disable it for hybrid designs. Keep effect UI layout dimensions independent of PNG resolution. Do not promise pixel parity with runtime until tested against identical source geometry, scaling, quality and animation time.

## V10.2 generator runtime preview
Use RuntimeSpritePreview for shared-effect preview/export in Built-in Render Pipeline, and GeneratorRuntimeEffects.Render only for explicit legacy compatibility. Preview scene lifetime must be scoped to a render call; never modify the selected scene Image. Preserve original JSON files and native legacy recipe interpretation. Editor snapshot helper is guarded by UNITY_EDITOR. See V10_2_README.md for restrictions and validation steps.

## V10.2.1 split preset catalogs
The main generator toolbar lists neutral shape presets only. Load shape changes shape/export geometry, clears captured source, retains the effect stack. The shared effects section lists runtime effect JSON, particle JSON and SpriteEffectPreset assets. Loading effects changes only effectJson, retaining shape, size, name and source. Open recipe JSON remains the backward-compatible full recipe import. Save Effects JSON defaults to the runtime Presets folder. Runtime rendering is unchanged.
