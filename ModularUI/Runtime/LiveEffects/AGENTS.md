# Live effects and shader modules

Modules/ has one script per effect; begin with the requested module only. Core/ holds shared controller, registry, geometry, quality and caches. Shader includes remain at Shaders/Includes. Editor/LiveEffects holds the inspector and baking tools.

- `UISpriteEffects` manages modular effects, materials, mesh lifecycle and animation. Extend `SpriteEffectModule` implementations rather than duplicating controllers.

- Modules cover color, gradient, outline, bevel, bezel, extrusion, glow, shadow, blur, shine, dissolve, pulse, liquid glass, lightning, volumetric light and particles. Double bezel supports independent ring widths, spacing and inner opacity; inner contour roundness still follows the source shape.

- `ImageEffectGeometry`, `SpriteEdgeFieldCache` and shader includes handle layout-space mapping, sliced UVs, cached contours and legacy sampling. Keep Image and TMP paths compatible; legacy sampling is approximate.

- Runtime effects: select the correct pipeline first. Baked RGB mask effects adjust existing channels, not source geometry; Live effects use `SpriteEffectModule`; Hybrid combines baked appearance with supported animation. For a new shader effect inspect `GlowEffect` and implement matching material properties and shader logic, including inactive defaults, bounded settings, padding, clipping and TMP compatibility where supported. Update material reset/cache paths and relevant shader variants; inspect generator bake shader and `GeneratorRuntimeEffects.IsShaderEffect` before marking an effect bakeable. Animated or live-only effects must not silently disappear during export.

- Runtime modules: create a public serializable concrete `SpriteEffectModule` with a parameterless constructor, stable unique `Id`, public Inspector settings and `Apply(Material,float,bool)`. Override `Animated` and `Padding` only when necessary. Use `[Preserve]` where needed; register the module in `SpriteEffectRegistry` for player builds (editor `EffectModuleDiscovery` alone is insufficient). Ensure `SerializeReference`, JSON round-trip, inspector discovery, multi-selection, disabled behavior, Undo, resource cleanup and runtime build compatibility. Never reuse another module ID.
