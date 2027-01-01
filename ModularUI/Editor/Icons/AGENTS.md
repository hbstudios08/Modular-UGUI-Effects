# Google Material Symbols
Start here for icons only.
- MaterialSymbolWindow.cs: search, preview, selection, import/placement UI.
- MaterialSymbolCatalog.cs: read gzipped glyph data from Data/ (editor-only). One variant cached; no font package or SVG importer needed.
- MaterialSymbolRasterizer.cs: supersampled nonzero winding rasterization; white RGB with alpha. No shaders or runtime scripts.
- MaterialSymbolAssets.cs: cache generated sprite PNGs under Assets/ModularUIIcons/Generated; dedicated atlas under Assets/ModularUIIcons. Never overwrite an existing sprite or change user assets. Atlas setup is best effort.
- MaterialSymbolPlacement.cs: native Image children and selected button layout; use Unity Undo; never reparent existing controls. Only direct TMP labels are optionally arranged. Existing custom layout groups may require manual adjustment.
- Screen Builder adds optional default icons after styling. No changes to generated screens unless user enables that option.
- Data is converted from official Google Material Symbols variable fonts and codepoint maps (Apache 2.0). See Data/SOURCE.txt and license. Each style has both FILL 0/1, optical size 24, weight 400, grade 0. Do not scan the binary data.
- Test search, previews, sprite cache/alpha, atlas registration, Undo and placement in Unity; verify both Built-in and SRP projects.
- Screen Builder optionally calls GetOrCreate with a BakedPalette; preset variants bake palette RGB/metallic reflection into the original coverage. The default Custom keeps the original white glyph path. Variants are cached using the MUITheme suffix and packed by the existing folder atlas; do not overwrite plain icons.
