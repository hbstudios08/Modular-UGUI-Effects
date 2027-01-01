# TextMeshPro

UIBakedText.cs handles baked palette selection and shared materials; TMPTextEffectAdapter.cs / TMPGradientCoordinates.cs handle live text. Relevant shaders: Resources/ModularUI/BakedTextSDF.shader and TMPUIEffects.shader. Validation: Editor/Validation/AtlasAndTextValidation.cs.

- `UIBakedText` provides shared SDF text materials and metallic palettes. TMP adapters handle text effects separately from Image geometry. Fallback fonts and secondary materials require explicit testing.

- SetFontAsset atomically releases the previous shared material, then assigns the selected TMP asset and source font material before rebuilding the baked cache. Screen Builder uses this method for explicit font overrides.

- All named text presets share one PresetData table. PresetFillColor exposes the representative tint for plain TMP fallback and the editor swatch. Existing palette IDs and numeric settings are unchanged.
