# Preset contracts

Resource paths must stay stable. ModularPresetLibrary.cs loads tint/recipe assets, SpriteEffectPreset.cs handles effect schema, PresetNames.cs owns aliases. Generated palette model lives in Runtime/Palettes.

- `ModularPresetLibrary`, `SpriteEffectPreset` and `PresetNames` own discovery, serialization and legacy aliases. Keep shape, effect, recipe, tint and particle schemas separate; use generic names and automatic discovery.

- Classify effect presets by active colors, not filenames. Keep neutral masks reusable across palettes.

- Presets: inspect the nearest existing JSON before generating a new one. For neutral geometry use `GeneratorPresets/White_RoundedRect.json` and `SpriteRecipe`; keep fill white, name the shape uniquely, set dimensions, padding and slicing appropriately. Effect layout size follows geometry changes. For live effect presets use `Resources/ModularUI/Presets/BurgundyButton.json` as a schema reference: `EffectPresetData` version 1 contains unique registered module IDs and each `json` value is a serialized JSON string, not an object. Use `EffectPresetData.Write/Read` to round-trip. For complete recipes use `Recipes/FramedPanel.json` and `SpriteRecipe`; for baked styles use `TintStyles/RubyButton.json` and `UIBakedSprite.StyleData`; keep palette metadata and gradient modes valid. For generated palettes use `Palettes/VioletAmber.json` and `ModularUIColorPalette` (four RGBA colors and appearance style); roles are derived automatically. For particles use `Particles/twinkling_stars.json` and the existing particle loader. Keep distinct schemas, unique asset names and existing preset contents; do not add hardcoded menu entries for automatically discovered assets.
