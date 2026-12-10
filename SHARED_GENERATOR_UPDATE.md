# Modular UI V10.1 — Shared Generator and Presets

Install both `UISpriteEffects` and `UISpriteGenerator` folders into their existing locations under Assets. Replace matching files in place; keep existing .meta files. Both folders are required for this combined editor update. Do not import a second copy of either package. V10 CPU runtime files and JSON effect/particle presets are preserved. This is not the proposed GPU parameter atlas update.

## Shared browser

Open Tools > UI Sprite Generator or select a Modular Sprite Effects component and click **Open Shared Preset Browser / Sprite Generator** (single or multiple selection). The dropdown contains the 14 original generator built-ins, nine white shape recipes, 33 existing effect presets and 12 particle presets (68 total in this distribution). It also discovers project SpriteEffectPreset assets and JSONs in the following folders:

- `UISpriteGenerator/Presets/`
- `Resources/ModularUI/GeneratorPresets/`
- `Resources/ModularUI/Presets/`
- `Resources/ModularUI/Particles/`

Load JSON accepts the original recipe, effect-stack and particle formats from any folder. Effect/particle JSON replaces the effect stack, keeps the generator's existing shape and native style; choose a white mask first for a neutral base. A generator recipe replaces the complete recipe. Save JSON saves a complete generator recipe including embedded effect JSON, snapshot time, and optional backdrop asset GUID. Save Effects JSON writes a legacy runtime-compatible effect stack (does not contain the generator shape or backdrop). Existing runtime resource preset loading is unchanged.

## Effects

Runtime effect modules use the same serializable classes and the existing editor bake shader. Add effect module exposes Color, Gradient, Glow, Blur, Outline, Shadow, Shine, Dissolve, Pulse, Bevel, Bezel, Extrusion and Liquid Glass with their existing controls. The original CPU generator fill, border, glow, shadow and bevel layers are retained and rendered first; avoid duplicating effects unless intended. Snapshot time determines animated shine and pulse values. Dissolve uses its amount. Glass optionally uses a fixed Texture2D backdrop; no changing-scene refraction in a PNG. Outer effects need enough transparent padding within the requested dimensions. Preview uses reduced resolution, export uses full resolution. Geometry is sampled in full recipe pixel units. The bake shader uses the legacy quality sampling rather than runtime cached SDF or GPU clock; visual parity is not guaranteed. Nine-slice metadata is retained but fixed gradients and glow can stretch after resizing.

Particles, lightning, volumetric light and custom modules without explicit shader support are live-only. They can be edited, saved, discovered and applied to existing components. The preview omits them with a warning; export is blocked unless the user explicitly enables Export without live-only effects. Sprite sheet export uses the same static base snapshot with the existing sheet animation transformations; it does not simulate runtime overlays or advance the runtime snapshot per frame. TMP supports applying module settings to existing text but not generating TMP font glyph sprites. Font-specific mapping may differ from Image preview.

## Apply or bake

- Generate & Save Sprite: bake the recipe and shader effects into one PNG. Assign it to a normal Image, use White tint, default material, and disable redundant live effects. Add its folder to your native Sprite Atlas. PNGs are ordinary sprites.
- Apply effects only (keep sprite): replace the effect stack on linked/selected components without modifying the existing sprite. A glass backdrop chosen in the generator is applied with a live glass module. A full recipe's native shape/size is not part of this operation.
- Generate base + apply live preset: creates a unique new PNG of the native generator layers without shared shader effects, assigns it to selected Images, then applies the shared modules live. Keeps RectTransform and buttons; sets Image color white and type Simple/Sliced as appropriate. Not available for TMP. Undo can restore scene component assignments but does not delete the generated asset. Baked targets must be restored first.

## Validation

Run Tools > Modular UI > Validate Shared Generator Presets. It loads discovered entries, round-trips module JSON, and renders a small texture for each of the 13 supported shader module types. Then run Validate Generator Installation for the original generator and sheet tests. Test actual appearance and atlas packing in Unity, especially outer effects, glass, and nine-slice. Unity compilation and rendering were not available in the packaging environment.

## V10.1.1 preview and editor correction
- Editable temporary module object: HideInHierarchy | DontSave instead of HideAndDontSave (which includes NotEditable).
- Runtime preset loading enables White mask base, preserving shape and outline-only masks, avoiding native layers competing with runtime styling. Toggle off for hybrid designs.
- Effect UI layout size controls shader distances independently of PNG resolution. Zero means PNG dimension; use target Image RectTransform size for UI Layout Units. Opening from a target initializes the dimensions. This is not a capture of the target's original sprite or its nine-slice geometry.
- Optional full-resolution preview. Default low-resolution preview remains for slower machines.
- Validation additionally checks shared serialized effect width is editable and changes persist.
- No runtime renderer changes. Cached SDF, screen-pixel scaling, target tint, source alpha and runtime quality settings can still produce differences; Unity compilation and visual testing required.
