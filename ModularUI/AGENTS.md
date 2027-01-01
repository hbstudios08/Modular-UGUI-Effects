# Modular UI — agent entry point

Unity uGUI / TMP toolkit. **Read this index first, then the one relevant feature guide and source file.** Do not recursively load the repository, every preset, every shader, or all AGENTS.md files. Use symbol/path search for direct dependencies; expand scope only to preserve affected interfaces and tests. Ask the user for confirmation before any task requiring whole-project source inspection. Prefer the latest cumulative package and targeted scripts; packaging unchanged files does not require inspecting their contents.

## Route the task
Paths are relative to this ModularUI folder; feature guides are scoped AGENTS.md files.

| Change | Start here |
|---|---|
| Button, Panel, Text, Dropdown, Input Field, Toggle, Slider/Progress Bar, Scroll View creation | Editor/Controls/Elements/<Element>Element.cs (RangeElement for Slider/Progress Bar); Editor/Controls/AGENTS.md |
| Google Material Symbols, icon picker, sprite generation | Editor/Icons/AGENTS.md; Editor/Icons/MaterialSymbolWindow.cs |
| Unified designer UI chrome, toolbar rail and theme selection | Runtime/DesignerTheme/DesignerTheme.cs; Editor/DesignerTheme/EditorDesignerTheme.cs; Runtime/DesignerTheme/AGENTS.md |
| Screen Builder, layout templates and reusable prefab sections | Editor/ScreenBuilder/AGENTS.md; Editor/ScreenBuilder/Templates/<Screen>.cs |
| Runtime screen definitions, dynamic loading, JSON and public API | Runtime/ScreenBuilder/AGENTS.md; Runtime/ScreenBuilder/ModularUIScreenRuntime.cs |
| Scroll View repeated rows, item counts/capacity, selection and list API | Runtime/ScreenBuilder/Lists/AGENTS.md; relevant builder and app data hooks |
| App variables, data bindings, persistent values and variable operations | Runtime/ScreenBuilder/App/Data/AGENTS.md; only the relevant Data script and app controller/design entry point |
| Named UI references, generated C# handles, aliases and runtime registry | Runtime/ScreenBuilder/References/; Editor/ScreenBuilder/References/ and scoped builder guides |
| Registered custom script actions, discovery and IL2CPP preservation | Runtime/ScreenBuilder/App/ScriptRegistry/AGENTS.md; Editor/ScriptRegistry; Editor/ScreenBuilder/App/ScriptRegistry/ScriptActionEditorGUI.cs |
| Runtime visual toolbox, canvas, properties, save and preview | Runtime/ScreenDesigner/AGENTS.md; Runtime/ScreenDesigner/RuntimeDesignerWorkspace.cs |
| Runtime device scale / safe area | Runtime/ScreenDesigner/RuntimeDesignerDevice.cs; workspace viewport mapping |
| Shared editor/runtime toolbar and runtime Look defaults | Runtime/ScreenDesigner/RuntimeDesignerToolbar.cs; ScreenDesignerControls in Runtime/ScreenBuilder/ModularUIScreenDefinition.cs |
| Optional module install and dependency rules | ../Update_ModularUI.py (module selection), Editor/Dev/ModularUIOptionalModules.cs |
| UI entrance, exit, button feedback and animation | Runtime/Animation/ModularUIAnimator.cs; Editor/Animation/ModularUIAnimatorInspector.cs; Runtime/Animation/AGENTS.md |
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
| Standalone UI particles, presets, migration | Runtime/Particles/ModularUIParticles.cs; Editor/Particles/; Runtime/Particles/AGENTS.md |
| Atmospheric overlays | Runtime/Overlays/ |
| Quick Start, Dev and Updates, atlas migration | Editor/Dev/ |
| Tests | Editor/Validation/AGENTS.md and matching validation file |

## Contracts
- Editor generation may depend on runtime, never the reverse. Keep existing Unity assemblies, namespaces, public APIs, serialized fields/enum values, preset/module IDs and .meta GUIDs stable. Keep existing user assets and prefab overrides.
- Keep Resources/ModularUI/{Presets,Recipes,TintStyles,Palettes,Particles}, GeneratorPresets, shader names and Shaders/Includes paths stable. No game-specific dependencies.
- When adding Screen Builder features, apply them to both the Editor Screen Builder and Runtime Visual Designer wherever applicable; keep optional module boundaries and existing-scene safety contracts.
- Keep shared material/mesh lifecycle, native Slider events, masking/clipping, Undo and multi-selection intact. For rendering changes validate the relevant preview/export path. No unrelated refactors or presets.
- Inspect the actual relevant source and run available targeted tests; distinguish static checks from Unity/editor/device execution. No version-specific README or changelog. Update the relevant scoped guide, not every guide. Deliver full cumulative packages.

## Installation
Fresh project: extract outside Assets and run Install_ModularUI.cmd, or copy ModularUI into Assets for a full installation. Select modules in the installer; dependencies are included automatically. Existing modules are retained and upgraded, never removed. For a new Core-only install use --modules core. Core retains the shared legacy particle runtime and migration; standalone particle editor tools are optional. Existing pre-folder-layout install: close Unity and run the package updater outside Assets, which backs up the toolkit and moves known scripts with their .meta files. Never overlay the reorganized folder onto old paths; duplicate classes and lost GUIDs can result. Existing ModularUIAtlases, scenes, prefabs and custom presets are left intact by the updater. Dev and Updates / Safe Migration is only for atlas maintenance.

- Hybrid layout feature: shared runtime model/geometry and native layout slots in Runtime/ScreenBuilder/{ScreenContainerLayout,ModularUILayoutContainer}.cs; editor controls in Editor/ScreenBuilder/Designer/ScreenDesignerContainers.cs; runtime controls in Runtime/ScreenDesigner/RuntimeDesignerContainers.cs. Keep both builders in parity; consult only their scoped guides and the changed feature scripts.

- Screen backgrounds: shared data and native rendering in Runtime/ScreenBuilder/{ScreenBackgroundSettings,ModularUIScreenBackground,ScreenBackgroundGradient}.cs; editor controls in Editor/ScreenBuilder/Designer/ScreenBackgroundEditor.cs; runtime controls in Runtime/ScreenDesigner/RuntimeDesignerBackground.cs. Use scoped guides.

- Multi-screen app projects and navigation: Editor/ScreenBuilder/App/ for authoring/generation; Runtime/ScreenBuilder/App/ for definition, routes and controller; Runtime/ScreenDesigner/RuntimeDesignerApp.cs for runtime app editing. Keep single-screen workflows and optional modules intact.
