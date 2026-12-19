# TextMeshPro

UIBakedText.cs handles baked palette selection and shared materials; TMPTextEffectAdapter.cs / TMPGradientCoordinates.cs handle live text. Relevant shaders: Resources/ModularUI/BakedTextSDF.shader and TMPUIEffects.shader. Validation: Editor/Validation/AtlasAndTextValidation.cs.

- `UIBakedText` provides shared SDF text materials and metallic palettes. TMP adapters handle text effects separately from Image geometry. Fallback fonts and secondary materials require explicit testing.
