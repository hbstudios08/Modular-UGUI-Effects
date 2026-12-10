# V10.2.1 — Separate shape and effect presets
Install over V10.2, preserving existing Unity .meta files.
- Toolbar: Load shape (basic white shapes only). Keeps existing effect modules; replaces geometry and import settings and clears captured source.
- Runtime effect modules: Load effect preset / Load effects JSON. Replaces the effect stack only. Includes runtime JSON, particle JSON (live-only), and SpriteEffectPreset assets. Refresh presets rescans both catalogs.
- Open recipe JSON remains the legacy full-design import. Colored legacy built-ins are no longer in the main shape dropdown; existing JSON recipes remain loadable. The separate sprite sheet generator is unchanged.
- Save Effects JSON defaults to Resources/ModularUI/Presets, allowing discovery by both tools.
- Run Tools > Modular UI > Validate Shared Generator Presets to test catalog isolation and rendering. Unity compilation and rendering are not tested here.
