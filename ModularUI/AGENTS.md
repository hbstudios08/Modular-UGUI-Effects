# Modular UI — agent entry point

Unity uGUI / TMP toolkit. **Read this index first, then the one relevant feature guide and source file.** Do not recursively load the repository, every preset, every shader, or all AGENTS.md files. Use symbol/path search for direct dependencies; expand scope only to preserve affected interfaces and tests.

## Route the task
Paths are relative to this ModularUI folder; feature guides are scoped AGENTS.md files.

| Change | Start here |
|---|---|
| Button, Panel, Text, Dropdown, Input Field, Toggle, Slider/Progress Bar, Scroll View creation | Editor/Controls/Elements/<Element>Element.cs (RangeElement for Slider/Progress Bar); Editor/Controls/AGENTS.md |
| Range geometry, arc, value or events | Runtime/Controls/ModularUIRangeControl.cs; Editor/Controls/ModularUINativeSliderInspector.cs for editor UI |
| Fill/gradient/alpha | Runtime/Baked/BakedGradient.cs; Editor/Baked/Inspectors/FillInspector.cs |
| Border, outline, universal appearance | Runtime/Baked/BakedBorderPreset.cs or BakedAppearanceStyle.cs; Editor/Baked/Inspectors/BorderInspector.cs or StyleInspector.cs |
| Baked bevel/shine settings | Editor/Baked/Inspectors/BevelInspector.cs or ShineInspector.cs; Runtime/Baked/UIBakedSprite.cs or BakedShine.cs |
| Shape, classic finish, sprite/atlas choice | Editor/Atlas/BakedAtlasPicker.cs; Editor/Baked/Inspectors/StyleInspector.cs |
| Stock masks, dimensions, circle/ring textures and circle outline thickness variants | Editor/Atlas/DefaultUIAtlasCreator.cs, CanonicalShapeMasks.cs, BakedAtlasPicker.cs, Editor/Baked/Inspectors/BorderInspector.cs, GeneratedUIAtlas.cs |
| Palette colors, text, role recipes | Runtime/Baked/BakedGradient.cs, Runtime/Text/UIBakedText.cs, Resources/ModularUI/TintStyles/<Palette><Role>.json |
| Palette Generator, themes, bulk replacement | Editor/Palettes/, Runtime/Palettes/ |
| Unified ModularUIImage modes/conversion | Runtime/Core/ModularUIImage.cs; Editor/Core/ModularUIImageInspector.cs |
| Live effect | Runtime/LiveEffects/Modules/<Effect>Effect.cs; relevant shader include only; Editor/LiveEffects/ for Inspector/export |
| Baked TMP or live TMP | Runtime/Text/; Resources/ModularUI/BakedTextSDF.shader or TMPUIEffects.shader |
| Shape/fill authoring, preview, PNG export, sheets | Editor/Generator/{Authoring,Shapes,Rendering,Export,Sheets}/; Editor/Generator/AGENTS.md |
| Preset discovery/schema | Runtime/Presets/; Editor/Presets/ModularPresetPicker.cs; nearest matching JSON |
| Particles, atmosphere | Runtime/Particles/ or Runtime/Overlays/; Resources/ModularUI/Particles/ |
| Quick Start, Dev and Updates, atlas migration | Editor/Dev/ |
| Tests | Editor/Validation/AGENTS.md and matching validation file |

## Contracts
- Editor generation may depend on runtime, never the reverse. Keep existing Unity assemblies, namespaces, public APIs, serialized fields/enum values, preset/module IDs and .meta GUIDs stable. Keep existing user assets and prefab overrides.
- Keep Resources/ModularUI/{Presets,Recipes,TintStyles,Palettes,Particles}, GeneratorPresets, shader names and Shaders/Includes paths stable. No game-specific dependencies.
- Keep shared material/mesh lifecycle, native Slider events, masking/clipping, Undo and multi-selection intact. For rendering changes validate the relevant preview/export path. No unrelated refactors or presets.
- Inspect the actual relevant source and run available targeted tests; distinguish static checks from Unity/editor/device execution. No version-specific README or changelog. Update the relevant scoped guide, not every guide. Deliver full cumulative packages.

## Installation
Fresh project: copy ModularUI into Assets. Existing pre-folder-layout install: close Unity and run the package updater outside Assets, which backs up the toolkit and moves known scripts with their .meta files. Never overlay the reorganized folder onto old paths; duplicate classes and lost GUIDs can result. Existing ModularUIAtlases, scenes, prefabs and custom presets are left intact by the updater. Dev and Updates / Safe Migration is only for atlas maintenance.
