# Modular UI Sprite Generator

## Install
Copy the UISpriteGenerator folder into your Unity project's Assets folder. Keep all C# files inside Editor. No third-party package is required. Open Tools > UI Sprite Generator. Select a preset and click Load preset. Adjust the fields, then Generate & Save Sprite. Unity imports the PNG as a single Sprite. Drag it to a UI Image; use Image Type Sliced for suitable nine-sliced panels/buttons. Save JSON to keep editable settings; PNGs alone do not retain recipes.

## Modules
- SpriteRecipe: serializable public settings and key/value extension parameters.
- SpriteModules: discovers parameterless concrete implementations using Unity Editor TypeCache.
- BuiltinShapes: signed distance functions (negative inside).
- BuiltinFills: pixel colors sampled in UV coordinates, bottom-left origin.
- SpriteRendererCore: ordered alpha compositing; shadow 0, glow 10, body/border 20.
- SpriteExport: PNG and TextureImporter settings.
- SpritePresets: built-in recipes.
- UISpriteGeneratorWindow: UI and preview.
- ExampleStripeFill: working example of a self-registering fill with its own inspector settings and JSON parameters.

## Extend without changing the window or renderer
Create a public, parameterless concrete class implementing ISpriteShape, ISpriteFill or ISpriteLayer in an Editor folder. Use a unique Name for each shape/fill. After Unity recompiles it is discovered automatically. Layers execute by Order then class name; add your own enable switch via ISpriteModuleGUI and recipe.Get/Set using a unique key. Shape and fill module GUIs display only when selected. Layer GUIs always display. Modules are shared instances, so keep them stateless and store parameters in the recipe. The sample StripeFill is already enabled as a selectable fill. Custom numeric options are persisted as moduleValues in JSON; extend ModuleValue if you need string or complex data. To add a preset, use Save JSON or edit SpritePresets. JSON files can be loaded from disk, not automatically enumerated in the preset dropdown.

## Design notes
- PNG output capped at 2048 x 2048; preview max dimension 384. Larger exports can take time.
- Glow and shadow require enough padding. The ellipse and non-square polygon distances are approximations, so border width can vary on non-square shapes.
- The Gold Coin preset is a metallic disk, not a detailed embossed coin. Ring = ellipse with fill disabled; square = rounded rectangle radius 0 and equal dimensions; pill = rounded rectangle with large radius. No text rendering. Sprite sheets are generated in the separate window described below.
- The two gradient fills share palette fields between body and border; solid border has its own color, metallic has its own palette.
- Nine-slice is manually configured; use left, bottom, right, top pixel values that encompass corners and effects. Full Rect mesh is configured. Nine-slice gradients stretch in the center.
- Editor-only generation: no generator code runs during gameplay. PNG and imported sprite assets are normal Unity assets.
- Source inspected for structure and basic consistency; not compiled or tested in Unity in this environment.

## Version 2 additions: neutral masks and animation sheets
The new independent sheet window is available via **Tools > UI Sprite Sheet Generator**, and from the main generator's **Open Sprite Sheet Generator** button. It copies the current recipe. Three neutral presets (White Button Mask, White Border Mask, White Spark Mask) are included for runtime styling. Existing 11 presets remain.

### Sheet workflow
Load a built-in sprite recipe or your saved recipe. Choose the animation module, frame size/count, columns, gap, margin, FPS and loop. Preview, scrub or pause. Export PNG up to 4096 pixels per dimension (or device maximum). The source recipe and sheet settings can be saved together in JSON and reloaded.

Animations: Pulse, Rotation, Scale, Fade, Shine, Color Transition, Burst (scale/fade), Custom Curves. These transform the generated sprite. They are not AI-generated art or individual particles. Add source padding and use a square frame for free rotation to avoid clipping. Loop sampling excludes the repeated endpoint; non-loop samples include it. For custom curves, make endpoints compatible yourself.

Automatic slicing uses the Unity 2D Sprite package's modern Sprite Editor Data Provider API via an optional reflection adapter. It does not use the removed TextureImporter.spritesheet setter. The PNG export still succeeds without the 2D Sprite package; manually slice it using Grid by Cell Size, frame width/height, sheet margin as offset and gap as padding, then delete any unused final-row cells. Optional animation clips target the Image or SpriteRenderer m_Sprite property and require successful automatic slicing. Frame names are numbered from top-left in row-major order. No custom atlas packer: use Unity's built-in Sprite Atlas.

### Extend animation modules
Create a public parameterless class in an Editor folder that implements ISpriteSheetAnimation and optionally ISpriteSheetAnimationGUI. Example:

```csharp
using UnityEngine;
using UnityEditor;
namespace ModularUISprites
{
    public sealed class WobbleAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name => "Wobble";
        public void Evaluate(float phase, SpriteSheetSettings settings, ref SpriteFrameTransform frame)
        {
            frame.angle = Mathf.Sin(phase * Mathf.PI * 2) * settings.Get("wobble.degrees", 15);
        }
        public void DrawSettings(SpriteSheetSettings settings)
        {
            settings.Set("wobble.degrees", EditorGUILayout.Slider("Degrees", settings.Get("wobble.degrees", 15), 0, 45));
        }
    }
}
```
The window discovers it automatically. FrameTransform exposes scale, angle, opacity, tint and shine; a completely new per-pixel behavior needs an extension to the rendering stage. The generator's original shape/fill/layer extension points still work.

### Validate
Run Tools > Modular UI > Validate Generator Installation. It checks a white shape's center/transparent corner and a five-frame sheet layout, then generates the sheet in memory. Test actual export/slicing in your Unity installation separately. Unity uGUI is needed for the optional UI Image clip type. No generator code runs in a player build.

## Bevel / bezel / extrusion update
- Runtime IDs: `bevel`, `bezel`, `extrusion`; independent modules registered in SpriteEffectRegistry. Defaults unchanged. Shared FxBevel.cginc is used by Image, bake and TMP paths. Image uses sampled alpha, TMP uses SDF threshold; widths are atlas texels, not screen pixels. Outer effects need mesh expansion/transparent padding. TMP effects are limited by glyph atlas padding. Image spatial restrictions (Simple Full Rect, nonrotated atlas) remain. Thick alpha edges and extrusion are approximations, not true geometry; double bezel is a sampled profile. No Unity compile or render test performed.
- New presets: RoyalGoldBezel, DoubleGoldBezel, SilverBevel, EmbossedText, ExtrudedGold.
- Generator adds BakedBevelLayer via existing discovery; settings stored in numeric moduleValues (bevel.*). No runtime dependency. Baked layer supports inner bevel, metal bezel, double bezel and engraved shading, not outer extrusion.
- Test original presets, TMP metallic per-character mapping, masking, particle texture override and new effects before shipping.

## V10.1 shared integration
See `SHARED_GENERATOR_UPDATE.md` at the package root. Both packages are required. The shared browser replaces the old built-in-only dropdown, supports the existing effect and particle JSON formats, and can save a complete recipe or legacy effect JSON. Shader modules render through the existing bake shader. Live overlays are editable/applicable but are not baked into PNGs.
