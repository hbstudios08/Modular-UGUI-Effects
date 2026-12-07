# Modular UI Toolkit — Unity

Two independent modules for Unity 2022.3 LTS / Unity 6-style uGUI projects. Designed against the public uGUI and Sprite Editor APIs; not compiled in an actual Unity installation here.

## Install
1. Extract this archive. Copy `UISpriteGenerator` and `UISpriteEffects` into your project's `Assets` folder. They can also be installed separately.
2. If the original UISpriteGenerator is installed, overwrite its matching files in place, keeping existing `.meta` files. Do NOT create a second copy of the same generator classes. The effects package is new and independent of your UIParticleEngine.
3. Keep the effects package's Resources and Shaders folders in their original relative locations. Unity uGUI (`com.unity.ugui`) is required. The Unity 2D Sprite package (`com.unity.2d.sprite`) is optional for automatic sprite-sheet slicing.
4. In Unity run **Tools > Modular UI > Validate Generator Installation** and **Validate Effects Installation**. Check the Console for compile/shader errors. These menu commands test structure and selected API paths; they do not certify final visuals or device performance.

## Quick start
- **Module 1:** Tools > UI Sprite Generator. Load White Button Mask, White Border Mask, or White Spark Mask. Customize the shape and export a transparent PNG. Save the source JSON recipe to edit the original design later.
- **Module 2:** Add that PNG (or any imported sprite) to a Canvas Image. Set Image Type to Simple, Use Sprite Mesh off, Image Color white. Add **UI > Effects > Modular Sprite Effects** (component class UISpriteEffects). Choose RoyalGold in its preset dropdown, click Apply, then edit modules directly in the Inspector.
- To animate the effect in Edit Mode, enable Animate In Editor while the component is selected. Play Mode animation is automatic for enabled animated modules.
- To create a sprite sheet from a generated design, click Open Sprite Sheet Generator in the first window, or use Tools > UI Sprite Sheet Generator. Export as a multiple-sprite PNG. Auto-slicing uses the optional 2D Sprite package. An optional AnimationClip can target a UI Image or SpriteRenderer.
- To pack existing sprites, use Unity's built-in Sprite Atlas. For the dynamic spatial shader effects, disable Allow Rotation and Tight Packing, and use Full Rect sprite meshes.

## Independence
The Generator is editor-only; no generator C# code enters a player build. Effects run in the editor and at runtime, using a GPU shader and a per-image material instance. No generator references, TMP references, Photon, Coffee UIParticle, cloud API or external assets are required by the effects package.

## Important limits
- Effects are for uGUI Image, not TMP, UI Toolkit, SpriteRenderer or background/scene blur. The underlying PNG is unchanged. Baked-in colors and glow cannot be fully separated; use neutral sprites for dynamic styling.
- Outer effects expand Simple Image quads when possible. Sliced/Tiled/Filled images and custom sprite meshes do not auto-expand; add transparent padding or bake effects for those cases. Rotated/tightly packed atlas sprites disable spatial filters. Do not apply the component to the Mask writer itself; put it on the masked child Image. Ordinary stencil and RectMask2D clipping paths are implemented but untested in Unity.
- Blur, glow and outline are bounded, approximate texture-neighborhood filters, not full-screen bloom or a multi-pass Gaussian. Radii are measured in texture pixels. Multiple simultaneous sampling effects and per-image materials can increase GPU cost and reduce batching. Use only where needed and profile on target devices.
- PNG baking captures one animation phase of the source sprite, not child text, CanvasGroup state, masking, nine-slice layout or a whole UI composition. Source sprites remain untouched. Output has transparent padding where needed.
- The sheet window creates animation frames from generator recipes, not AI character art. Rotation/scaling can clip if the recipe lacks padding. Burst is scale/fade, not a particle simulation. Native Sprite Atlas is deliberately not duplicated.

Read each module's README for APIs, presets, extension interfaces and verification instructions.
