# Sprite generator

Start with Authoring/UISpriteGeneratorWindow.cs or SpriteRecipe.cs; Shapes/ owns shape/fill/layer implementations; Rendering/ owns preview and runtime integration; Export/ owns PNG slicing/masks; Sheets/ owns animation. For atlas defaults see ../Atlas/AGENTS.md. Test ../Validation/SpriteGeneratorValidation.cs. Read only the relevant subfolder.

- `SpriteRecipe`, `SpriteModules`, `BuiltinShapes` and `BuiltinFills` define authoring data and geometry.

- `UISpriteGeneratorWindow` manages independent shape, grayscale and colored selectors. `SharedSpritePresets` connects the shared catalog. Expose one White Rounded Rectangle shape (the JSON asset); keep built-in numeric slots stable for compatibility. Native legacy styling is edited under Colored / Custom (Legacy), not shape settings. Named effects reset native styling to neutral, and editing modules clears the named effect selection. Complete legacy recipes remain loadable through JSON, not a dedicated selector. Canvas & Shape starts with fill enable and contains effect editing; advanced rendering is collapsed, and selected Image capture is not exposed or automatic.

- `GeneratorRuntimeEffects` and `RuntimeSpritePreview` reuse runtime effects for preview/export; `SpriteRendererCore` provides CPU rendering. Keep preview and exported results consistent. Generated styled shapes automatically use the existing compatibility blit when an SRP is active; do not mutate useLegacyBake (neutral mask export rejects explicit legacy mode). Preserve generated frame semantics and reserve outer-effect space in the fallback. Exact camera-based Image comparisons and captured sources remain Built-in-only.

- `SpriteExport` handles PNG import and slicing; `BakedMaskExport` creates RGB masks. Canvas padding is separate from shape inset and effect fitting. Preserve outer effects when enabled; estimate slicing from actual effect extents. Do not slice circles.

- Generator-only modules: implement `ISpriteShape`, `ISpriteFill` or `ISpriteLayer` in `Editor/Generator/Shapes`, with a public parameterless constructor for `SpriteModules` discovery. Use unique shape/fill names, deterministic layer order, and `ISpriteModuleGUI.DrawSettings(SpriteRecipe)` for settings where needed. See `ExampleStripeFill` and `BakedBevelLayer`; keep recipe module keys stable and validate both preview and export. Do not reference editor classes from runtime code.

Shape and named effect preset selection, reapplication, effect JSON loading, and canvas dimension or shape changes reset effect layout size to current canvas dimensions and synchronize the comparison test size. Manual size overrides remain editable until the next such change. Complete recipe JSON loading preserves explicit saved layout dimensions.

Standalone particle JSON belongs to Modular UI Particles, not the generator catalog; keep legacy effect JSON deserialization intact.
